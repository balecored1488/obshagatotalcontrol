using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.ExternalApi;
using TotalControl.Infrastructure.Security;

namespace TotalControl.Infrastructure.Clients
{
    /// <summary>
    /// Хранит JWT внешней системы и обновляет его по истечении срока.
    /// Токен кэшируется в памяти процесса, поэтому параллельные синхронизации
    /// не выполняют повторный вход.
    /// </summary>
    public interface IExternalStudentTokenProvider
    {
        Task<string> GetTokenAsync(CancellationToken cancellationToken = default);

        /// <summary>Сбрасывает кэш: вызывается, если внешняя система отклонила токен.</summary>
        void Invalidate();
    }

    public class ExternalStudentTokenProvider : IExternalStudentTokenProvider
    {
        public const string HttpClientName = "ExternalStudentAuth";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<ExternalStudentApiOptions> _options;
        private readonly ILogger<ExternalStudentTokenProvider> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private string? _token;
        private DateTimeOffset _refreshAt = DateTimeOffset.MinValue;

        public ExternalStudentTokenProvider(
            IHttpClientFactory httpClientFactory,
            IOptionsMonitor<ExternalStudentApiOptions> options,
            ILogger<ExternalStudentTokenProvider> logger)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
            _logger = logger;
        }

        public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
        {
            var options = _options.CurrentValue;

            if (!string.IsNullOrWhiteSpace(options.BearerToken))
            {
                return options.BearerToken.Trim();
            }

            if (!string.IsNullOrWhiteSpace(_token) && DateTimeOffset.UtcNow < _refreshAt)
            {
                return _token;
            }

            await _gate.WaitAsync(cancellationToken);
            try
            {
                if (!string.IsNullOrWhiteSpace(_token) && DateTimeOffset.UtcNow < _refreshAt)
                {
                    return _token;
                }

                var (token, expiresAt) = await RequestTokenAsync(options, cancellationToken);
                _token = token;

                var refreshAt = expiresAt - TimeSpan.FromSeconds(Math.Max(0, options.TokenRefreshSecondsBeforeExpiry));
                if (refreshAt <= DateTimeOffset.UtcNow)
                {
                    refreshAt = expiresAt;
                }

                _refreshAt = refreshAt;

                _logger.LogInformation(
                    "Получен JWT внешней системы, действует до {ExpiresAt:u}", expiresAt);

                return token;
            }
            finally
            {
                _gate.Release();
            }
        }

        public void Invalidate()
        {
            _token = null;
            _refreshAt = DateTimeOffset.MinValue;
        }

        private async Task<(string Token, DateTimeOffset ExpiresAt)> RequestTokenAsync(
            ExternalStudentApiOptions options,
            CancellationToken cancellationToken)
        {
            if (!options.IsConfigured)
            {
                throw new ExternalServiceException(
                    "Интеграция с внешней системой студентов не настроена (ExternalStudentApi:BaseUrl).",
                    StatusCodes.Status503ServiceUnavailable);
            }

            if (!options.HasCredentials)
            {
                throw new ExternalServiceException(
                    "Не заданы учётные данные внешней системы " +
                    "(ExternalStudentApi:Email и ExternalStudentApi:Password).",
                    StatusCodes.Status503ServiceUnavailable);
            }

            var uri = new Uri(new Uri(options.BaseUrl), options.AuthPath.TrimStart('/'));
            var client = _httpClientFactory.CreateClient(HttpClientName);

            using var request = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = JsonContent.Create(
                    new ExternalAuthRequest { Email = options.Email, Password = options.Password },
                    options: JsonOptions)
            };

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError("Внешняя система не ответила за {Timeout} с при выдаче токена", options.TimeoutSeconds);
                throw new ExternalServiceException(
                    "Внешняя система студентов не ответила в отведённое время.",
                    StatusCodes.Status503ServiceUnavailable);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка получения токена внешней системы");
                throw new ExternalServiceException(
                    "Внешняя система студентов недоступна.",
                    StatusCodes.Status503ServiceUnavailable);
            }

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _logger.LogWarning("Внешняя система отклонила учётные данные интеграции: {Status}",
                        (int)response.StatusCode);
                    throw new ExternalServiceException(
                        "Внешняя система студентов отклонила учётные данные интеграции.",
                        StatusCodes.Status502BadGateway);
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Внешняя система вернула код {Status} при выдаче токена",
                        (int)response.StatusCode);
                    throw new ExternalServiceException(
                        $"Внешняя система студентов вернула ошибку {(int)response.StatusCode} при выдаче токена.",
                        response.StatusCode == HttpStatusCode.ServiceUnavailable
                            ? StatusCodes.Status503ServiceUnavailable
                            : StatusCodes.Status502BadGateway);
                }

                ExternalAuthResponse? payload;
                try
                {
                    payload = await response.Content.ReadFromJsonAsync<ExternalAuthResponse>(
                        JsonOptions, cancellationToken);
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Некорректный ответ внешней системы при выдаче токена");
                    throw new ExternalServiceException(
                        "Внешняя система студентов вернула некорректный ответ.",
                        StatusCodes.Status502BadGateway);
                }

                if (payload?.Token is not { Length: > 0 } token)
                {
                    _logger.LogError("Внешняя система вернула пустой токен");
                    throw new ExternalServiceException(
                        "Внешняя система студентов не вернула токен доступа.",
                        StatusCodes.Status502BadGateway);
                }

                var expiresAt = payload.ExpiresAt.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(payload.ExpiresAt.Value, DateTimeKind.Utc))
                    : DateTimeOffset.UtcNow.AddHours(24);

                return (token, expiresAt);
            }
        }
    }
}
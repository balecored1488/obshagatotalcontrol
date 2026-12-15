using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.ExternalApi;
using TotalControl.Infrastructure.Security;

namespace TotalControl.Infrastructure.Clients
{
    /// <summary>Клиент справочника студентов внешней системы.</summary>
    public interface IExternalStudentApiClient
    {
        Task<ExternalStudentsFetchResult> FetchStudentsAsync(CancellationToken cancellationToken = default);
    }

    public class ExternalStudentApiClient : IExternalStudentApiClient
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;
        private readonly IExternalStudentTokenProvider _tokenProvider;
        private readonly IOptionsMonitor<ExternalStudentApiOptions> _options;
        private readonly ILogger<ExternalStudentApiClient> _logger;

        public ExternalStudentApiClient(
            HttpClient httpClient,
            IExternalStudentTokenProvider tokenProvider,
            IOptionsMonitor<ExternalStudentApiOptions> options,
            ILogger<ExternalStudentApiClient> logger)
        {
            _httpClient = httpClient;
            _tokenProvider = tokenProvider;
            _options = options;
            _logger = logger;
        }

        public async Task<ExternalStudentsFetchResult> FetchStudentsAsync(CancellationToken cancellationToken = default)
        {
            var options = _options.CurrentValue;

            if (!options.IsConfigured)
            {
                throw new ExternalServiceException(
                    "Интеграция с внешней системой студентов не настроена (ExternalStudentApi:BaseUrl).",
                    StatusCodes.Status503ServiceUnavailable);
            }

            var payload = await GetStudentsAsync(options, cancellationToken);
            var result = new ExternalStudentsFetchResult();

            foreach (var item in payload)
            {
                result.ReceivedCount++;

                if (item.Id <= 0)
                {
                    result.SkippedCount++;
                    AddWarning(result, "запись без идентификатора студента");
                    continue;
                }

                if (!item.IsStudent)
                {
                    result.SkippedCount++;
                    AddWarning(result, $"студент {item.Id} не является зачисленным");
                    continue;
                }

                if (!item.LivesInDormitory)
                {
                    result.SkippedCount++;
                    AddWarning(result, $"студент {item.Id} не проживает в общежитии");
                    continue;
                }

                result.Students.Add(new ExternalStudentRecord
                {
                    ExternalStudentId = item.Id.ToString(),
                    FullName = string.IsNullOrWhiteSpace(item.FullName)
                        ? $"Студент {item.Id}"
                        : item.FullName.Trim(),
                    Email = string.IsNullOrWhiteSpace(item.Email) ? null : item.Email.Trim(),
                    GroupName = string.IsNullOrWhiteSpace(item.GroupName) ? null : item.GroupName.Trim()
                });
            }

            _logger.LogInformation(
                "Внешняя система: получено {Received}, принято {Accepted}, пропущено {Skipped}",
                result.ReceivedCount, result.Students.Count, result.SkippedCount);

            return result;
        }

        private async Task<List<ExternalStudentDto>> GetStudentsAsync(
            ExternalStudentApiOptions options,
            CancellationToken cancellationToken)
        {
            var token = await _tokenProvider.GetTokenAsync(cancellationToken);

            var response = await SendAsync(options, token, cancellationToken);

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                // Токен мог быть отозван: один раз пробуем получить новый.
                response.Dispose();
                _logger.LogWarning("Внешняя система отклонила токен ({Status}), выполняется повторный вход",
                    (int)response.StatusCode);

                _tokenProvider.Invalidate();
                token = await _tokenProvider.GetTokenAsync(cancellationToken);
                response = await SendAsync(options, token, cancellationToken);
            }

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _logger.LogWarning("Внешняя система повторно отклонила токен: {Status}", (int)response.StatusCode);
                    throw new ExternalServiceException(
                        "Внешняя система студентов отклонила токен доступа.",
                        StatusCodes.Status502BadGateway);
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Внешняя система вернула код {Status} на списке студентов",
                        (int)response.StatusCode);

                    throw new ExternalServiceException(
                        $"Внешняя система студентов вернула ошибку {(int)response.StatusCode}.",
                        response.StatusCode == HttpStatusCode.ServiceUnavailable
                            ? StatusCodes.Status503ServiceUnavailable
                            : StatusCodes.Status502BadGateway);
                }

                try
                {
                    var students = await response.Content.ReadFromJsonAsync<List<ExternalStudentDto>>(
                        JsonOptions, cancellationToken);

                    return students ?? new List<ExternalStudentDto>();
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Некорректный JSON от внешней системы на списке студентов");
                    throw new ExternalServiceException(
                        "Внешняя система студентов вернула некорректный ответ.",
                        StatusCodes.Status502BadGateway);
                }
            }
        }

        private async Task<HttpResponseMessage> SendAsync(
            ExternalStudentApiOptions options,
            string token,
            CancellationToken cancellationToken)
        {
            var uri = new Uri(new Uri(options.BaseUrl), options.StudentsPath.TrimStart('/'));

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            try
            {
                return await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError("Внешняя система не ответила за {Timeout} с", options.TimeoutSeconds);
                throw new ExternalServiceException(
                    "Внешняя система студентов не ответила в отведённое время.",
                    StatusCodes.Status503ServiceUnavailable);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Ошибка обращения к внешней системе студентов");
                throw new ExternalServiceException(
                    "Внешняя система студентов недоступна.",
                    StatusCodes.Status503ServiceUnavailable);
            }
        }

        private static void AddWarning(ExternalStudentsFetchResult result, string message)
        {
            if (result.Warnings.Count < 20)
            {
                result.Warnings.Add($"Пропущено: {message}.");
            }
        }
    }
}
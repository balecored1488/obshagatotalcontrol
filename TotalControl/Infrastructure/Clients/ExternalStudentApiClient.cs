using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TotalControl.Infrastructure.ExternalApi;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;

namespace TotalControl.Infrastructure.Clients
{
    
    public interface IExternalStudentApiClient
    {

        Task<ExternalStudentsFetchResult> FetchStudentsAsync(CancellationToken cancellationToken = default);
    }

    public class ExternalStudentApiClient : IExternalStudentApiClient
    {
        public const string HttpClientName = "ExternalStudentApi";

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;
        private readonly ExternalStudentApiOptions _options;
        private readonly ILogger<ExternalStudentApiClient> _logger;

        public ExternalStudentApiClient(
            HttpClient httpClient,
            IOptions<ExternalStudentApiOptions> options,
            ILogger<ExternalStudentApiClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<ExternalStudentsFetchResult> FetchStudentsAsync(CancellationToken cancellationToken = default)
        {
            if (!_options.IsConfigured)
            {
                throw new ExternalServiceException(
                    "Интеграция с внешней системой студентов не настроена (ExternalStudentApi:BaseUrl).",
                    StatusCodes.Status503ServiceUnavailable);
            }

            if (string.IsNullOrWhiteSpace(_options.BearerToken))
            {
                throw new ExternalServiceException(
                    "Не задан токен доступа к внешней системе (ExternalStudentApi:BearerToken). " +
                    "Внешний API использует JWT и двухфакторную авторизацию, поэтому токен задаётся конфигурацией.",
                    StatusCodes.Status503ServiceUnavailable);
            }

            var result = new ExternalStudentsFetchResult();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var page = 1;

            while (page <= _options.MaxPages)
            {
                var pageResult = await FetchPageAsync(page, cancellationToken);
                result.PagesLoaded++;

                var items = pageResult.Items ?? new List<ExternalApplicationDto>();
                if (items.Count == 0)
                {
                    break;
                }

                foreach (var item in items)
                {
                    result.ReceivedCount++;

                    if (!IsEnrolledStudent(item, out var reason))
                    {
                        result.SkippedCount++;
                        if (result.Warnings.Count < 20)
                        {
                            result.Warnings.Add($"Заявление {item.Id} пропущено: {reason}.");
                        }

                        continue;
                    }

                    var externalId = item.ApplicantId.ToString();
                    if (!seen.Add(externalId))
                    {
                        result.SkippedCount++;
                        continue;
                    }

                    result.Students.Add(new ExternalStudentRecord
                    {
                        ExternalStudentId = externalId,
                        FullName = string.IsNullOrWhiteSpace(item.ApplicantFullName)
                            ? $"Абитуриент {externalId}"
                            : item.ApplicantFullName.Trim(),
                        Email = string.IsNullOrWhiteSpace(item.ApplicantEmail) ? null : item.ApplicantEmail.Trim(),
                        GroupName = string.IsNullOrWhiteSpace(item.GroupName) ? null : item.GroupName.Trim()
                    });
                }

                var totalPages = pageResult.TotalPages > 0
                    ? pageResult.TotalPages
                    : (int)Math.Ceiling(pageResult.TotalCount / (double)Math.Max(1, pageResult.PageSize));

                if (items.Count < Math.Max(1, pageResult.PageSize) || page >= totalPages)
                {
                    break;
                }

                page++;
            }

            if (page > _options.MaxPages)
            {
                result.Warnings.Add($"Достигнут предел страниц ({_options.MaxPages}); загружены не все записи.");
                _logger.LogWarning("Синхронизация остановлена на пределе {MaxPages} страниц", _options.MaxPages);
            }

            _logger.LogInformation(
                "Внешняя система: получено {Received}, принято {Accepted}, пропущено {Skipped}, страниц {Pages}",
                result.ReceivedCount, result.Students.Count, result.SkippedCount, result.PagesLoaded);

            return result;
        }

        private async Task<ExternalPagedResult<ExternalApplicationDto>> FetchPageAsync(int page, CancellationToken cancellationToken)
        {
            var path = _options.StudentsPath.TrimStart('/');
            var pageSize = Math.Clamp(_options.PageSize, 1, 200);

            var query = new List<string>
            {
                $"Page={page}",
                $"PageSize={pageSize}"
            };

            if (!string.IsNullOrWhiteSpace(_options.EnrolledStatus))
            {
                query.Add($"Status={Uri.EscapeDataString(_options.EnrolledStatus)}");
            }

            var uri = new Uri(new Uri(_options.BaseUrl), $"{path}?{string.Join("&", query)}");

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.BearerToken);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError("Внешняя система не ответила за {Timeout} с", _options.TimeoutSeconds);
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

            using (response)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _logger.LogWarning("Внешняя система отклонила токен: {Status}", (int)response.StatusCode);
                    throw new ExternalServiceException(
                        "Внешняя система студентов отклонила токен доступа.",
                        StatusCodes.Status502BadGateway);
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Внешняя система вернула код {Status} на странице {Page}",
                        (int)response.StatusCode, page);

                    throw new ExternalServiceException(
                        $"Внешняя система студентов вернула ошибку {(int)response.StatusCode}.",
                        response.StatusCode == HttpStatusCode.ServiceUnavailable
                            ? StatusCodes.Status503ServiceUnavailable
                            : StatusCodes.Status502BadGateway);
                }

                try
                {
                    var payload = await response.Content.ReadFromJsonAsync<ExternalPagedResult<ExternalApplicationDto>>(
                        JsonOptions, cancellationToken);

                    return payload ?? new ExternalPagedResult<ExternalApplicationDto>();
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Некорректный JSON от внешней системы на странице {Page}", page);
                    throw new ExternalServiceException(
                        "Внешняя система студентов вернула некорректный ответ.",
                        StatusCodes.Status502BadGateway);
                }
            }
        }

        private static bool IsEnrolledStudent(ExternalApplicationDto item, out string reason)
        {
            if (item.ApplicantId <= 0)
            {
                reason = "некорректный идентификатор абитуриента";
                return false;
            }

            var enrolled = string.Equals(item.EnrollmentStatus, "Enrolled", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(item.Status, "Enrolled", StringComparison.OrdinalIgnoreCase);

            if (!item.IsStudent && !enrolled)
            {
                reason = "абитуриент не является студентом";
                return false;
            }

            reason = string.Empty;
            return true;
        }
    }
}

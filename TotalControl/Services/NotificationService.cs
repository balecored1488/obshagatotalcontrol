using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TotalControl.Context;
using TotalControl.DTOs.Common;
using TotalControl.DTOs.Notifications;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;

namespace TotalControl.Services
{
    /// <summary>Отправка уведомлений по e-mail.</summary>
    public interface IEmailSender
    {
        /// <summary>
        /// Отправляет письмо. Возвращает признак успеха; при неудаче бросает исключение с причиной.
        /// </summary>
        Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Отправка почты: SMTP либо запись файла в каталог (локальный режим разработки).
    /// </summary>
    public class EmailSender : IEmailSender
    {
        private readonly EmailOptions _options;
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(IOptions<EmailOptions> options, ILogger<EmailSender> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(to))
            {
                throw new InvalidOperationException("Не указан адрес электронной почты получателя.");
            }

            if (string.Equals(_options.Mode, "Smtp", StringComparison.OrdinalIgnoreCase))
            {
                await SendViaSmtpAsync(to, subject, body, cancellationToken);
                return;
            }

            await WriteToMailDropAsync(to, subject, body, cancellationToken);
        }

        private async Task SendViaSmtpAsync(string to, string subject, string body, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(_options.Smtp.Host))
            {
                throw new InvalidOperationException("Не настроен SMTP-сервер (Email:Smtp:Host).");
            }

            using var message = new MailMessage(_options.From, to, subject, body);
            using var client = new SmtpClient(_options.Smtp.Host, _options.Smtp.Port)
            {
                EnableSsl = _options.Smtp.UseSsl
            };

            if (!string.IsNullOrWhiteSpace(_options.Smtp.User))
            {
                client.Credentials = new NetworkCredential(_options.Smtp.User, _options.Smtp.Password);
            }

            await client.SendMailAsync(message, cancellationToken);
        }

        private async Task WriteToMailDropAsync(string to, string subject, string body, CancellationToken cancellationToken)
        {
            var directory = Path.Combine(AppContext.BaseDirectory, _options.MailDropDirectory);
            Directory.CreateDirectory(directory);

            var safeName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.eml";
            var path = Path.Combine(directory, safeName);

            var content =
                $"From: {_options.From}{Environment.NewLine}" +
                $"To: {to}{Environment.NewLine}" +
                $"Subject: {subject}{Environment.NewLine}" +
                $"Date: {DateTime.UtcNow:R}{Environment.NewLine}" +
                $"{Environment.NewLine}{body}";

            await File.WriteAllTextAsync(path, content, cancellationToken);
            _logger.LogInformation("Письмо сохранено в локальный каталог отправки: {Path}", path);
        }
    }

    /// <summary>Сервис уведомлений студентов.</summary>
    public interface INotificationService
    {
        Task<PagedResponseDto<NotificationDto>> GetAsync(NotificationQueryDto query, CancellationToken cancellationToken = default);

        Task<NotificationDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<NotificationDto> CreateAsync(CreateNotificationRequestDto request, CancellationToken cancellationToken = default);

        Task<NotificationDto> RetryAsync(long id, CancellationToken cancellationToken = default);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApiContext _context;
        private readonly IEmailSender _emailSender;
        private readonly IAuditLogger _audit;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            ApiContext context,
            IEmailSender emailSender,
            IAuditLogger audit,
            ILogger<NotificationService> logger)
        {
            _context = context;
            _emailSender = emailSender;
            _audit = audit;
            _logger = logger;
        }

        public async Task<PagedResponseDto<NotificationDto>> GetAsync(NotificationQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.Notifications.AsNoTracking();

            if (query.StudentId.HasValue)
            {
                source = source.Where(n => n.StudentId == query.StudentId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                var status = ParseStatus(query.Status);
                source = source.Where(n => n.DeliveryStatus == status);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();
                source = source.Where(n => EF.Functions.Like(n.Title, $"%{search}%")
                                           || EF.Functions.Like(n.Message, $"%{search}%"));
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    StudentId = n.StudentId,
                    StudentFullName = n.Student.FullName,
                    StudentEmail = n.Student.Email,
                    Title = n.Title,
                    Message = n.Message,
                    CreatedAt = n.CreatedAt,
                    DeliveryStatus = n.DeliveryStatus.ToString()
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<NotificationDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<NotificationDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            return await _context.Notifications
                .AsNoTracking()
                .Where(n => n.Id == id)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    StudentId = n.StudentId,
                    StudentFullName = n.Student.FullName,
                    StudentEmail = n.Student.Email,
                    Title = n.Title,
                    Message = n.Message,
                    CreatedAt = n.CreatedAt,
                    DeliveryStatus = n.DeliveryStatus.ToString()
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundAppException($"Уведомление с идентификатором {id} не найдено.");
        }

        public async Task<NotificationDto> CreateAsync(CreateNotificationRequestDto request, CancellationToken cancellationToken = default)
        {
            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken)
                ?? throw new NotFoundAppException($"Студент с идентификатором {request.StudentId} не найден.");

            var notification = new Notification
            {
                StudentId = student.Id,
                Title = request.Title.Trim(),
                Message = request.Message.Trim(),
                CreatedAt = DateTime.UtcNow,
                DeliveryStatus = NotificationStatus.PENDING
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync(cancellationToken);

            await DeliverAsync(notification, student.Email, cancellationToken);

            await _audit.LogAsync(AuditActions.NotificationCreated, nameof(Notification), notification.Id,
                new { notification.StudentId, Status = notification.DeliveryStatus.ToString() }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(notification.Id, cancellationToken);
        }

        public async Task<NotificationDto> RetryAsync(long id, CancellationToken cancellationToken = default)
        {
            var notification = await _context.Notifications
                .Include(n => n.Student)
                .FirstOrDefaultAsync(n => n.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Уведомление с идентификатором {id} не найдено.");

            if (notification.DeliveryStatus == NotificationStatus.SENT)
            {
                throw new ConflictAppException("Уведомление уже доставлено.");
            }

            notification.DeliveryStatus = NotificationStatus.PENDING;
            await _context.SaveChangesAsync(cancellationToken);

            await DeliverAsync(notification, notification.Student.Email, cancellationToken);

            await _audit.LogAsync(AuditActions.NotificationResent, nameof(Notification), notification.Id,
                new { Status = notification.DeliveryStatus.ToString() }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(notification.Id, cancellationToken);
        }

        /// <summary>
        /// Пытается доставить письмо на e-mail из сущности студента.
        /// Результат фиксируется в статусе доставки, ошибка не прерывает работу API.
        /// </summary>
        private async Task DeliverAsync(Notification notification, string? email, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                notification.DeliveryStatus = NotificationStatus.FAILED;
                _logger.LogWarning(
                    "Уведомление {NotificationId}: у студента {StudentId} не указан e-mail, доставка невозможна",
                    notification.Id, notification.StudentId);
                return;
            }

            try
            {
                await _emailSender.SendAsync(email, notification.Title, notification.Message, cancellationToken);
                notification.DeliveryStatus = NotificationStatus.SENT;
                _logger.LogInformation("Уведомление {NotificationId} отправлено на {Email}", notification.Id, email);
            }
            catch (Exception ex)
            {
                notification.DeliveryStatus = NotificationStatus.FAILED;
                _logger.LogError(ex, "Не удалось отправить уведомление {NotificationId} на {Email}", notification.Id, email);
            }
        }

        private static NotificationStatus ParseStatus(string value)
        {
            if (!Enum.TryParse<NotificationStatus>(value, true, out var status) || !Enum.IsDefined(status))
            {
                throw new ValidationAppException(
                    $"Недопустимый статус доставки: {value}. Допустимые значения: PENDING, SENT, FAILED.");
            }

            return status;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using TotalControl.Context;
using TotalControl.DTOs.AbsenceRules;
using TotalControl.DTOs.Common;
using TotalControl.Infrastructure.Audit;
using TotalControl.Infrastructure.Exceptions;
using TotalControl.Infrastructure.Security;
using TotalControl.Models;

namespace TotalControl.Services
{
    /// <summary>Сервис правил отсутствия.</summary>
    public interface IAbsenceRuleService
    {
        Task<PagedResponseDto<AbsenceRuleDto>> GetAsync(AbsenceRuleQueryDto query, CancellationToken cancellationToken = default);

        Task<AbsenceRuleDto> GetByIdAsync(long id, CancellationToken cancellationToken = default);

        Task<AbsenceRuleDto> CreateAsync(CreateAbsenceRuleRequestDto request, CancellationToken cancellationToken = default);

        Task<AbsenceRuleDto> UpdateAsync(long id, UpdateAbsenceRuleRequestDto request, CancellationToken cancellationToken = default);

        Task<AbsenceRuleDto> UpdateStatusAsync(long id, UpdateAbsenceRuleStatusRequestDto request, CancellationToken cancellationToken = default);
    }

    public class AbsenceRuleService : IAbsenceRuleService
    {
        private readonly ApiContext _context;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IAuditLogger _audit;

        public AbsenceRuleService(ApiContext context, ICurrentUserAccessor currentUser, IAuditLogger audit)
        {
            _context = context;
            _currentUser = currentUser;
            _audit = audit;
        }

        public async Task<PagedResponseDto<AbsenceRuleDto>> GetAsync(AbsenceRuleQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.AbsenceRules.AsNoTracking();

            if (query.IsActive.HasValue)
            {
                source = source.Where(r => r.IsActive == query.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var search = query.Search.Trim();
                source = source.Where(r => EF.Functions.Like(r.Name, $"%{search}%")
                                           || (r.Description != null && EF.Functions.Like(r.Description, $"%{search}%")));
            }

            var totalCount = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderBy(r => r.Name)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(r => new AbsenceRuleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    CreatedBy = r.CreatedBy,
                    CreatedByName = r.Creator.Employee != null ? r.Creator.Employee.FullName : r.Creator.Login,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    ReprimandsCount = r.Reprimands.Count
                })
                .ToListAsync(cancellationToken);

            return PagedResponseDto<AbsenceRuleDto>.Create(items, totalCount, query.Page, query.PageSize);
        }

        public async Task<AbsenceRuleDto> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        {
            return await _context.AbsenceRules
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => new AbsenceRuleDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description,
                    IsActive = r.IsActive,
                    CreatedBy = r.CreatedBy,
                    CreatedByName = r.Creator.Employee != null ? r.Creator.Employee.FullName : r.Creator.Login,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    ReprimandsCount = r.Reprimands.Count
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundAppException($"Правило отсутствия с идентификатором {id} не найдено.");
        }

        public async Task<AbsenceRuleDto> CreateAsync(CreateAbsenceRuleRequestDto request, CancellationToken cancellationToken = default)
        {
            var current = _currentUser.RequireUser();
            var name = request.Name.Trim();

            var duplicate = await _context.AbsenceRules
                .AnyAsync(r => r.Name == name, cancellationToken);

            if (duplicate)
            {
                throw new ConflictAppException($"Правило с названием «{name}» уже существует.");
            }

            var now = DateTime.UtcNow;
            var rule = new AbsenceRule
            {
                Name = name,
                Description = request.Description?.Trim(),
                IsActive = request.IsActive,
                CreatedBy = current.UserId,
                CreatedAt = now,
                UpdatedAt = now
            };

            _context.AbsenceRules.Add(rule);
            await _context.SaveChangesAsync(cancellationToken);

            await _audit.LogAsync(AuditActions.AbsenceRuleCreated, nameof(AbsenceRule), rule.Id,
                new { rule.Name, rule.IsActive }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(rule.Id, cancellationToken);
        }

        public async Task<AbsenceRuleDto> UpdateAsync(long id, UpdateAbsenceRuleRequestDto request, CancellationToken cancellationToken = default)
        {
            var rule = await _context.AbsenceRules
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Правило отсутствия с идентификатором {id} не найдено.");

            var name = request.Name.Trim();

            var duplicate = await _context.AbsenceRules
                .AnyAsync(r => r.Name == name && r.Id != id, cancellationToken);

            if (duplicate)
            {
                throw new ConflictAppException($"Правило с названием «{name}» уже существует.");
            }

            rule.Name = name;
            rule.Description = request.Description?.Trim();
            rule.UpdatedAt = DateTime.UtcNow;

            await _audit.LogAsync(AuditActions.AbsenceRuleUpdated, nameof(AbsenceRule), rule.Id,
                new { rule.Name }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }

        public async Task<AbsenceRuleDto> UpdateStatusAsync(long id, UpdateAbsenceRuleStatusRequestDto request, CancellationToken cancellationToken = default)
        {
            if (request.IsActive is null)
            {
                throw new ValidationAppException("Признак активности обязателен.");
            }

            var rule = await _context.AbsenceRules
                .FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
                ?? throw new NotFoundAppException($"Правило отсутствия с идентификатором {id} не найдено.");

            var newValue = request.IsActive.Value;
            if (rule.IsActive == newValue)
            {
                throw new ConflictAppException($"Правило уже имеет значение активности {newValue}.");
            }

            rule.IsActive = newValue;
            rule.UpdatedAt = DateTime.UtcNow;

            await _audit.LogAsync(AuditActions.AbsenceRuleStatusChanged, nameof(AbsenceRule), rule.Id,
                new { IsActive = newValue }, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return await GetByIdAsync(id, cancellationToken);
        }
    }
}

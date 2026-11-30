using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Lines;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class LineService(
    ILineRepository lineRepository,
    IDepartmentRepository departmentRepository,
    ICurrentUserService currentUserService,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<LineService> logger) : ILineService
{
    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public Task<PagedResponse<LineResponse>> GetPagedAsync(
        LineFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        ValidateSearchLength(filter.Search);

        if (currentUserService.UserId.HasValue && !currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
            filter.DepartmentId = departmentId;
        }

        return lineRepository.GetPagedAsync(filter, cancellationToken);
    }

    public async Task<LineResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var line = await lineRepository.GetByIdAsync(id, cancellationToken);
        if (line is null)
        {
            throw new NotFoundException($"Lini dengan ID {id} tidak ditemukan.");
        }

        if (!currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
            if (line.DepartmentId != departmentId)
            {
                throw new ForbiddenException("Anda tidak memiliki akses ke lini dari departemen lain.");
            }
        }

        return line;
    }

    public async Task<LineResponse> CreateAsync(CreateLineRequest request, CancellationToken cancellationToken = default)
    {
        if (!await departmentRepository.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {request.DepartmentId} tidak ditemukan.");
        }

        var normalizedName = request.Name.Trim();
        if (await lineRepository.ExistsByNameInDepartmentAsync(normalizedName, request.DepartmentId, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Lini '{normalizedName}' sudah ada di departemen tersebut.");
        }

        var now = DateTime.UtcNow;
        var line = new Line
        {
            DepartmentId = request.DepartmentId,
            Name = normalizedName,
            CreatedAt = now,
            UpdatedAt = now
        };

        await lineRepository.AddAsync(line, cancellationToken);
        logger.LogInformation("Lini {LineId} ({LineName}) berhasil dibuat pada Departemen {DepartmentId}", line.Id, line.Name, line.DepartmentId);

        return await lineRepository.GetByIdAsync(line.Id, cancellationToken) ?? throw new NotFoundException("Lini tidak ditemukan.");
    }

    public async Task UpdateAsync(int id, UpdateLineRequest request, CancellationToken cancellationToken = default)
    {
        var line = await lineRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (line is null)
        {
            throw new NotFoundException($"Lini dengan ID {id} tidak ditemukan.");
        }

        if (!await departmentRepository.ExistsAsync(request.DepartmentId, cancellationToken))
        {
            throw new NotFoundException($"Departemen dengan ID {request.DepartmentId} tidak ditemukan.");
        }

        var normalizedName = request.Name.Trim();
        if (await lineRepository.ExistsByNameInDepartmentAsync(normalizedName, request.DepartmentId, excludeId: id, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Lini '{normalizedName}' sudah ada di departemen tersebut.");
        }

        line.DepartmentId = request.DepartmentId;
        line.Name = normalizedName;
        line.UpdatedAt = DateTime.UtcNow;

        await lineRepository.UpdateAsync(line, cancellationToken);
        logger.LogInformation("Lini {LineId} berhasil diperbarui", id);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var line = await lineRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (line is null)
        {
            throw new NotFoundException($"Lini dengan ID {id} tidak ditemukan.");
        }

        await lineRepository.DeleteAsync(line, cancellationToken);
        logger.LogInformation("Lini {LineId} berhasil dihapus", id);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }
}
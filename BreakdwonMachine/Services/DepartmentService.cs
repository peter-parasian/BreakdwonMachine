using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Departments;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Mappings;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class DepartmentService(
    IDepartmentRepository departmentRepository,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<DepartmentService> logger) : IDepartmentService
{
    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public Task<PagedResponse<DepartmentResponse>> GetPagedAsync(
        DepartmentFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        ValidateSearchLength(filter.Search);
        return departmentRepository.GetPagedAsync(filter, cancellationToken);
    }

    public async Task<DepartmentResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await departmentRepository.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Departemen dengan ID {id} tidak ditemukan.");
        }

        return department;
    }

    public async Task<DepartmentResponse> CreateAsync(
        CreateDepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        if (await departmentRepository.ExistsByNameAsync(normalizedName, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Departemen '{normalizedName}' sudah ada.");
        }

        var now = DateTime.UtcNow;
        var department = new Department
        {
            Name = normalizedName,
            CreatedAt = now,
            UpdatedAt = now
        };

        await departmentRepository.AddAsync(department, cancellationToken);
        logger.LogInformation("Departemen {DepartmentId} ({DepartmentName}) berhasil dibuat", department.Id, department.Name);

        return department.ToResponse();
    }

    public async Task UpdateAsync(
        int id,
        UpdateDepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var department = await departmentRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Departemen dengan ID {id} tidak ditemukan.");
        }

        var normalizedName = request.Name.Trim();
        if (await departmentRepository.ExistsByNameAsync(normalizedName, excludeId: id, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Departemen '{normalizedName}' sudah ada.");
        }

        department.Name = normalizedName;
        department.UpdatedAt = DateTime.UtcNow;

        await departmentRepository.UpdateAsync(department, cancellationToken);
        logger.LogInformation("Departemen {DepartmentId} berhasil diperbarui", id);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await departmentRepository.GetTrackedByIdAsync(id, cancellationToken);
        if (department is null)
        {
            throw new NotFoundException($"Departemen dengan ID {id} tidak ditemukan.");
        }

        await departmentRepository.DeleteAsync(department, cancellationToken);
        logger.LogInformation("Departemen {DepartmentId} berhasil dihapus", id);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }
}
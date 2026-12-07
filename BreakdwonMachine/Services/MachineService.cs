using BreakdwonMachine.Dtos.Common;
using BreakdwonMachine.Dtos.Machines;
using BreakdwonMachine.Entities;
using BreakdwonMachine.Exceptions;
using BreakdwonMachine.Interfaces;
using BreakdwonMachine.Options;
using Microsoft.Extensions.Options;

namespace BreakdwonMachine.Services;

public sealed class MachineService(
    IMachineRepository machineRepository,
    ILineRepository lineRepository,
    IDepartmentRepository departmentRepository,
    ICurrentUserService currentUserService,
    IOptions<ListQueryOptions> listQueryOptions,
    ILogger<MachineService> logger) : IMachineService
{
    private readonly int _minSearchLength = listQueryOptions.Value.MinSearchLength;

    public Task<PagedResponse<MachineResponse>> GetPagedAsync(
        MachineFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        ValidateSearchLength(filter.Search);

        if (!currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");
            filter.DepartmentId = departmentId;

            if (string.Equals(currentUserService.Role, UserRoles.LeaderProduction, StringComparison.Ordinal))
            {
                filter.LineId = currentUserService.LineId
                    ?? throw new ForbiddenException("Akun LeaderProduction wajib terhubung ke lini produksi.");
            }
        }

        return machineRepository.GetPagedAsync(filter, cancellationToken);
    }

    public async Task<MachineResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var machine = await machineRepository.GetByIdAsync(id, cancellationToken);
        if (machine is null)
        {
            throw new NotFoundException($"Mesin dengan ID {id} tidak ditemukan.");
        }

        if (!currentUserService.IsSuperAdmin && !currentUserService.IsAdmin)
        {
            var departmentId = currentUserService.DepartmentId
                ?? throw new ForbiddenException("Akun Anda belum terhubung ke departemen.");

            var inDepartment = machine.Assignments.Any(a => a.DepartmentId == departmentId);
            if (!inDepartment)
            {
                throw new ForbiddenException("Anda tidak memiliki akses ke mesin dari departemen lain.");
            }

            if (string.Equals(currentUserService.Role, UserRoles.LeaderProduction, StringComparison.Ordinal))
            {
                var lineId = currentUserService.LineId
                    ?? throw new ForbiddenException("Akun LeaderProduction wajib terhubung ke lini produksi.");
                if (!machine.Assignments.Any(a => a.LineId == lineId))
                {
                    throw new ForbiddenException("Anda tidak memiliki akses ke mesin di luar lini produksi Anda.");
                }
            }
        }

        return machine;
    }

    public async Task<MachineResponse> CreateAsync(
        CreateMachineRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        if (await machineRepository.ExistsByNameAsync(normalizedName, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Mesin '{normalizedName}' sudah terdaftar.");
        }

        var machineLines = await ValidateAndBuildMachineLinesAsync(request.Assignments, cancellationToken);
        var normalizedStatus = NormalizeAndValidateMachineStatus(request.Status);
        var now = DateTime.UtcNow;

        var machine = new Machine
        {
            Name = normalizedName,
            Status = normalizedStatus,
            CreatedAt = now,
            UpdatedAt = now,
            MachineLines = machineLines
        };

        await machineRepository.AddAsync(machine, cancellationToken);
        logger.LogInformation("Mesin {MachineId} ({MachineName}) berhasil dibuat pada {LineCount} lini", machine.Id, machine.Name, machineLines.Count);

        return await machineRepository.GetByIdAsync(machine.Id, cancellationToken) ?? throw new NotFoundException("Mesin tidak ditemukan.");
    }

    public async Task UpdateAsync(
        int id,
        UpdateMachineRequest request,
        CancellationToken cancellationToken = default)
    {
        var machine = await machineRepository.GetTrackedWithLinesByIdAsync(id, cancellationToken);
        if (machine is null)
        {
            throw new NotFoundException($"Mesin dengan ID {id} tidak ditemukan.");
        }

        var normalizedName = request.Name.Trim();
        if (await machineRepository.ExistsByNameAsync(normalizedName, excludeId: id, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Mesin '{normalizedName}' sudah terdaftar.");
        }

        var validatedLines = await ValidateAndBuildMachineLinesAsync(request.Assignments, cancellationToken);
        var normalizedStatus = NormalizeAndValidateMachineStatus(request.Status ?? machine.Status);

        machine.Name = normalizedName;
        machine.Status = normalizedStatus;
        machine.UpdatedAt = DateTime.UtcNow;

        var targetLineIds = validatedLines.Select(ml => ml.LineId).ToHashSet();

        foreach (var existing in machine.MachineLines.Where(ml => !targetLineIds.Contains(ml.LineId)).ToList())
        {
            machine.MachineLines.Remove(existing);
        }

        var existingLineIds = machine.MachineLines.Select(ml => ml.LineId).ToHashSet();
        foreach (var item in validatedLines.Where(ml => !existingLineIds.Contains(ml.LineId)))
        {
            machine.MachineLines.Add(item);
        }

        await machineRepository.UpdateAsync(machine, cancellationToken);
        logger.LogInformation("Mesin {MachineId} berhasil diperbarui", id);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var machine = await machineRepository.GetTrackedWithLinesByIdAsync(id, cancellationToken);
        if (machine is null)
        {
            throw new NotFoundException($"Mesin dengan ID {id} tidak ditemukan.");
        }

        await machineRepository.DeleteAsync(machine, cancellationToken);
        logger.LogInformation("Mesin {MachineId} berhasil dihapus", id);
    }

    private void ValidateSearchLength(string? search)
    {
        if (!string.IsNullOrWhiteSpace(search) && search.Trim().Length < _minSearchLength)
        {
            throw new ValidationException($"Kata kunci pencarian minimal {_minSearchLength} karakter.");
        }
    }

    private static string NormalizeAndValidateMachineStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return MachineStatuses.Operasional;
        }

        var trimmed = status.Trim();
        var matched = MachineStatuses.AllStatuses.FirstOrDefault(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
        if (matched is null)
        {
            throw new ValidationException("Status mesin tidak valid. Pilihan: Operasional, Rusak, Pending, Pemeriksaan, Perbaikan.");
        }

        return matched;
    }

    private async Task<List<MachineLine>> ValidateAndBuildMachineLinesAsync(
        IReadOnlyCollection<MachineAssignmentRequest> assignments,
        CancellationToken cancellationToken)
    {
        if (assignments.Select(a => a.LineId).Distinct().Count() != assignments.Count)
        {
            throw new ValidationException("Terdapat duplikat LineId pada daftar penempatan mesin.");
        }

        var existingDepartmentIds = await departmentRepository.GetExistingIdsAsync(
            assignments.Select(a => a.DepartmentId),
            cancellationToken);

        var lineDepartmentMap = await lineRepository.GetLineDepartmentMapAsync(
            assignments.Select(a => a.LineId),
            cancellationToken);

        foreach (var assignment in assignments)
        {
            if (!existingDepartmentIds.Contains(assignment.DepartmentId))
            {
                throw new NotFoundException($"Departemen dengan ID {assignment.DepartmentId} tidak ditemukan.");
            }

            if (!lineDepartmentMap.TryGetValue(assignment.LineId, out var actualDepartmentId))
            {
                throw new NotFoundException($"Lini dengan ID {assignment.LineId} tidak ditemukan.");
            }

            if (actualDepartmentId != assignment.DepartmentId)
            {
                throw new ValidationException($"Lini ID {assignment.LineId} bukan bagian dari Departemen ID {assignment.DepartmentId}.");
            }
        }

        return assignments.Select(a => new MachineLine { LineId = a.LineId }).ToList();
    }
}
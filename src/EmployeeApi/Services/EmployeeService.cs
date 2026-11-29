using EmployeeApi.Data;
using EmployeeApi.Dtos;
using EmployeeApi.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EmployeeApi.Services;

public class EmployeeService(AppDbContext db, ILogger<EmployeeService> logger, TimeProvider timeProvider) : IEmployeeService
{
    public async Task<PagedResponse<EmployeeResponse>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = db.Employees.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => EmployeeResponse.FromEntity(e))
            .ToListAsync(cancellationToken);

        logger.LogDebug("Retrieved {Count} of {Total} employees (page {Page}, size {PageSize})", items.Count, total, page, pageSize);
        return new PagedResponse<EmployeeResponse>(items, page, pageSize, total);
    }

    public async Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (employee is null)
        {
            logger.LogInformation("Employee {EmployeeId} not found", id);
            return null;
        }

        return EmployeeResponse.FromEntity(employee);
    }

    public async Task<EmployeeResponse> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(request.Email);
        await EnsureEmailIsUniqueAsync(email, excludeId: null, cancellationToken);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            Department = request.Department?.Trim(),
            Position = request.Position?.Trim(),
            Salary = request.Salary,
            HireDate = request.HireDate!.Value,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.Employees.Add(employee);
        await SaveChangesAsync(email, cancellationToken);

        logger.LogInformation("Created employee {EmployeeId}", employee.Id);
        return EmployeeResponse.FromEntity(employee);
    }

    public async Task<EmployeeResponse?> UpdateAsync(int id, EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employee = await db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (employee is null)
        {
            logger.LogInformation("Cannot update employee {EmployeeId}: not found", id);
            return null;
        }

        var email = NormalizeEmail(request.Email);
        await EnsureEmailIsUniqueAsync(email, excludeId: id, cancellationToken);

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = email;
        employee.Department = request.Department?.Trim();
        employee.Position = request.Position?.Trim();
        employee.Salary = request.Salary;
        employee.HireDate = request.HireDate!.Value;
        employee.UpdatedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        await SaveChangesAsync(email, cancellationToken);

        logger.LogInformation("Updated employee {EmployeeId}", id);
        return EmployeeResponse.FromEntity(employee);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            logger.LogInformation("Cannot delete employee {EmployeeId}: not found", id);
            return false;
        }

        logger.LogInformation("Deleted employee {EmployeeId}", id);
        return true;
    }

    private async Task SaveChangesAsync(string email, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsEmailUniqueViolation(ex))
        {
            // A concurrent request inserted the same email between the uniqueness check and the save.
            logger.LogWarning("Rejected duplicate employee email (unique constraint)");
            throw new DuplicateEmailException(email);
        }
    }

    internal static bool IsEmailUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 } sqliteEx
        && sqliteEx.Message.Contains("Employees.Email", StringComparison.Ordinal);

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private async Task EnsureEmailIsUniqueAsync(string email, int? excludeId, CancellationToken cancellationToken)
    {
        var exists = await db.Employees.AnyAsync(
            e => e.Email == email && (excludeId == null || e.Id != excludeId),
            cancellationToken);

        if (exists)
        {
            logger.LogWarning("Rejected duplicate employee email");
            throw new DuplicateEmailException(email);
        }
    }
}

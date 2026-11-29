using EmployeeApi.Dtos;

namespace EmployeeApi.Services;

public interface IEmployeeService
{
    Task<PagedResponse<EmployeeResponse>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default);

    Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="DuplicateEmailException">An employee with the same email already exists.</exception>
    Task<EmployeeResponse> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default);

    /// <returns>The updated employee, or <c>null</c> if it does not exist.</returns>
    /// <exception cref="DuplicateEmailException">Another employee with the same email already exists.</exception>
    Task<EmployeeResponse?> UpdateAsync(int id, EmployeeRequest request, CancellationToken cancellationToken = default);

    /// <returns><c>true</c> if the employee was deleted; <c>false</c> if it does not exist.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public class DuplicateEmailException(string email)
    : Exception($"An employee with email '{email}' already exists.")
{
    public string Email { get; } = email;
}

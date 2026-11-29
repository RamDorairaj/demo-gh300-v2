using System.ComponentModel.DataAnnotations;
using EmployeeApi.Models;

namespace EmployeeApi.Dtos;

/// <summary>Payload used to create or update an employee.</summary>
public class EmployeeRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Department { get; set; }

    [StringLength(100)]
    public string? Position { get; set; }

    [Range(typeof(decimal), "0", "10000000")]
    public decimal Salary { get; set; }

    [Required]
    public DateOnly? HireDate { get; set; }
}

/// <summary>Employee representation returned by the API.</summary>
public record EmployeeResponse(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string? Department,
    string? Position,
    decimal Salary,
    DateOnly HireDate,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static EmployeeResponse FromEntity(Employee e) => new(
        e.Id, e.FirstName, e.LastName, e.Email, e.Department, e.Position,
        e.Salary, e.HireDate, e.CreatedAtUtc, e.UpdatedAtUtc);
}

/// <summary>A page of results.</summary>
public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

namespace EmployeeApi.Models;

public class Employee
{
    public int Id { get; set; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string Email { get; set; }

    public string? Department { get; set; }

    public string? Position { get; set; }

    public decimal Salary { get; set; }

    public DateOnly HireDate { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

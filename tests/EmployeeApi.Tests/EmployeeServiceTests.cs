using EmployeeApi.Dtos;
using EmployeeApi.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeApi.Tests;

public class EmployeeServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private EmployeeService CreateService() =>
        new(_database.CreateContext(), NullLogger<EmployeeService>.Instance, TimeProvider.System);

    private static EmployeeRequest NewRequest(string email = "jane.doe@example.com") => new()
    {
        FirstName = " Jane ",
        LastName = "Doe",
        Email = email,
        Department = "Engineering",
        Position = "Developer",
        Salary = 95000.50m,
        HireDate = new DateOnly(2023, 5, 1),
    };

    [Fact]
    public async Task CreateAsync_PersistsEmployee_AndNormalizesInput()
    {
        var created = await CreateService().CreateAsync(NewRequest("Jane.Doe@Example.com"));

        Assert.True(created.Id > 0);
        Assert.Equal("Jane", created.FirstName);
        Assert.Equal("jane.doe@example.com", created.Email);

        var fetched = await CreateService().GetByIdAsync(created.Id);
        Assert.NotNull(fetched);
        Assert.Equal(95000.50m, fetched.Salary);
        Assert.Equal(new DateOnly(2023, 5, 1), fetched.HireDate);
        Assert.Equal(DateTimeKind.Utc, fetched.CreatedAtUtc.Kind);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_Throws()
    {
        await CreateService().CreateAsync(NewRequest());

        await Assert.ThrowsAsync<DuplicateEmailException>(
            () => CreateService().CreateAsync(NewRequest("JANE.DOE@example.com")));
    }

    [Fact]
    public async Task IsEmailUniqueViolation_DetectsSqliteUniqueIndexError()
    {
        // Simulates two concurrent inserts that both passed the service's pre-check.
        await using (var first = _database.CreateContext())
        {
            first.Employees.Add(new Models.Employee { FirstName = "X", LastName = "Y", Email = "race@example.com" });
            await first.SaveChangesAsync();
        }

        await using var second = _database.CreateContext();
        second.Employees.Add(new Models.Employee { FirstName = "X", LastName = "Y", Email = "race@example.com" });
        var ex = await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(() => second.SaveChangesAsync());

        Assert.True(EmployeeService.IsEmailUniqueViolation(ex));
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        Assert.Null(await CreateService().GetByIdAsync(12345));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsRequestedPage()
    {
        for (var i = 0; i < 5; i++)
        {
            await CreateService().CreateAsync(NewRequest($"user{i}@example.com"));
        }

        var page = await CreateService().GetAllAsync(page: 2, pageSize: 2);

        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal("user2@example.com", page.Items[0].Email);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFields()
    {
        var created = await CreateService().CreateAsync(NewRequest());
        var request = NewRequest();
        request.Position = "Lead Developer";
        request.Salary = 120000m;

        var updated = await CreateService().UpdateAsync(created.Id, request);

        Assert.NotNull(updated);
        Assert.Equal("Lead Developer", updated.Position);
        Assert.Equal(120000m, updated.Salary);
        Assert.True(updated.UpdatedAtUtc >= created.UpdatedAtUtc);
    }

    [Fact]
    public async Task UpdateAsync_SameEmailForSameEmployee_Succeeds()
    {
        var created = await CreateService().CreateAsync(NewRequest());

        var updated = await CreateService().UpdateAsync(created.Id, NewRequest());

        Assert.NotNull(updated);
    }

    [Fact]
    public async Task UpdateAsync_EmailOfOtherEmployee_Throws()
    {
        await CreateService().CreateAsync(NewRequest("first@example.com"));
        var second = await CreateService().CreateAsync(NewRequest("second@example.com"));

        await Assert.ThrowsAsync<DuplicateEmailException>(
            () => CreateService().UpdateAsync(second.Id, NewRequest("first@example.com")));
    }

    [Fact]
    public async Task UpdateAsync_Missing_ReturnsNull()
    {
        Assert.Null(await CreateService().UpdateAsync(999, NewRequest()));
    }

    [Fact]
    public async Task DeleteAsync_RemovesEmployee()
    {
        var created = await CreateService().CreateAsync(NewRequest());

        Assert.True(await CreateService().DeleteAsync(created.Id));
        Assert.Null(await CreateService().GetByIdAsync(created.Id));
        Assert.False(await CreateService().DeleteAsync(created.Id));
    }
}

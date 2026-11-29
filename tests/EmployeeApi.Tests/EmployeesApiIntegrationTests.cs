using System.Net;
using System.Net.Http.Json;
using EmployeeApi.Data;
using EmployeeApi.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeApi.Tests;

public sealed class EmployeeApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}

internal static class ServiceCollectionExtensions
{
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var descriptor in services.Where(d => d.ServiceType == typeof(T)).ToList())
        {
            services.Remove(descriptor);
        }
    }
}

public class EmployeesApiIntegrationTests : IDisposable
{
    private readonly EmployeeApiFactory _factory = new();
    private readonly HttpClient _client;

    public EmployeesApiIntegrationTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static object ValidPayload(string email = "ada@example.com") => new
    {
        firstName = "Ada",
        lastName = "Lovelace",
        email,
        department = "Engineering",
        position = "Engineer",
        salary = 100000,
        hireDate = "2024-01-15",
    };

    [Fact]
    public async Task Crud_RoundTrip_Works()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/employees", ValidPayload());
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.NotNull(created);
        Assert.Equal($"/api/Employees/{created.Id}", createResponse.Headers.Location!.AbsolutePath);

        var fetched = await _client.GetFromJsonAsync<EmployeeResponse>($"/api/employees/{created.Id}");
        Assert.Equal("Ada", fetched!.FirstName);

        var list = await _client.GetFromJsonAsync<PagedResponse<EmployeeResponse>>("/api/employees");
        Assert.Equal(1, list!.TotalCount);

        var updateResponse = await _client.PutAsJsonAsync($"/api/employees/{created.Id}", ValidPayload("ada.l@example.com"));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<EmployeeResponse>();
        Assert.Equal("ada.l@example.com", updated!.Email);

        var deleteResponse = await _client.DeleteAsync($"/api/employees/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var missing = await _client.GetAsync($"/api/employees/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidPayload_Returns400WithValidationErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/employees", new { firstName = "", email = "not-an-email", salary = -5 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("FirstName", problem.Errors.Keys);
        Assert.Contains("LastName", problem.Errors.Keys);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Salary", problem.Errors.Keys);
        Assert.Contains("HireDate", problem.Errors.Keys);
    }

    [Fact]
    public async Task Create_DuplicateEmail_Returns409()
    {
        await _client.PostAsJsonAsync("/api/employees", ValidPayload());

        var response = await _client.PostAsJsonAsync("/api/employees", ValidPayload());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/employees?page=0")]
    [InlineData("/api/employees?pageSize=101")]
    public async Task GetAll_InvalidPaging_Returns400(string url)
    {
        var response = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}

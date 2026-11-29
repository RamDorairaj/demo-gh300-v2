using EmployeeApi.Controllers;
using EmployeeApi.Dtos;
using EmployeeApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EmployeeApi.Tests;

public class EmployeesControllerTests
{
    private static readonly EmployeeResponse SampleEmployee = new(
        1, "Jane", "Doe", "jane@example.com", "Engineering", "Developer",
        1000m, new DateOnly(2024, 1, 1), DateTime.UtcNow, DateTime.UtcNow);

    private static EmployeesController CreateController(IEmployeeService service)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddMvcCore().Services
            .AddProblemDetails()
            .BuildServiceProvider();

        return new EmployeesController(service, NullLogger<EmployeesController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
            ProblemDetailsFactory = services.GetRequiredService<ProblemDetailsFactory>(),
        };
    }

    [Fact]
    public async Task GetById_Existing_ReturnsOk()
    {
        var controller = CreateController(new FakeEmployeeService { Employee = SampleEmployee });

        var result = await controller.GetById(1, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(SampleEmployee, ok.Value);
    }

    [Fact]
    public async Task GetById_Missing_Returns404Problem()
    {
        var controller = CreateController(new FakeEmployeeService());

        var result = await controller.GetById(1, CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
        Assert.IsType<ProblemDetails>(problem.Value);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        var controller = CreateController(new FakeEmployeeService { Employee = SampleEmployee });

        var result = await controller.Create(new EmployeeRequest(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(EmployeesController.GetById), created.ActionName);
        Assert.Equal(1, created.RouteValues!["id"]);
    }

    [Fact]
    public async Task Create_DuplicateEmail_Returns409()
    {
        var controller = CreateController(new FakeEmployeeService { ThrowDuplicate = true });

        var result = await controller.Create(new EmployeeRequest(), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
    }

    [Fact]
    public async Task Update_Missing_Returns404()
    {
        var controller = CreateController(new FakeEmployeeService());

        var result = await controller.Update(1, new EmployeeRequest(), CancellationToken.None);

        var problem = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public async Task Delete_Existing_ReturnsNoContent()
    {
        var controller = CreateController(new FakeEmployeeService { Employee = SampleEmployee });

        Assert.IsType<NoContentResult>(await controller.Delete(1, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_Missing_Returns404()
    {
        var controller = CreateController(new FakeEmployeeService());

        var result = Assert.IsType<ObjectResult>(await controller.Delete(1, CancellationToken.None));
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
    }

    private sealed class FakeEmployeeService : IEmployeeService
    {
        public EmployeeResponse? Employee { get; init; }

        public bool ThrowDuplicate { get; init; }

        public Task<PagedResponse<EmployeeResponse>> GetAllAsync(int page, int pageSize, CancellationToken cancellationToken = default) =>
            Task.FromResult(new PagedResponse<EmployeeResponse>(Employee is null ? [] : [Employee], page, pageSize, Employee is null ? 0 : 1));

        public Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Employee);

        public Task<EmployeeResponse> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default) =>
            ThrowDuplicate ? throw new DuplicateEmailException(request.Email) : Task.FromResult(Employee!);

        public Task<EmployeeResponse?> UpdateAsync(int id, EmployeeRequest request, CancellationToken cancellationToken = default) =>
            ThrowDuplicate ? throw new DuplicateEmailException(request.Email) : Task.FromResult(Employee);

        public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Employee is not null);
    }
}

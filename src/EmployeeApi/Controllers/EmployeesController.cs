using System.ComponentModel.DataAnnotations;
using EmployeeApi.Dtos;
using EmployeeApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EmployeesController(IEmployeeService employeeService, ILogger<EmployeesController> logger) : ControllerBase
{
    /// <summary>Lists employees with paging.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResponse<EmployeeResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<EmployeeResponse>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await employeeService.GetAllAsync(page, pageSize, cancellationToken));
    }

    /// <summary>Gets an employee by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var employee = await employeeService.GetByIdAsync(id, cancellationToken);
        return employee is null ? NotFoundProblem(id) : Ok(employee);
    }

    /// <summary>Creates a new employee.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponse>> Create(EmployeeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await employeeService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (DuplicateEmailException ex)
        {
            return ConflictProblem(ex);
        }
    }

    /// <summary>Updates an existing employee.</summary>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<EmployeeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeResponse>> Update(int id, EmployeeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await employeeService.UpdateAsync(id, request, cancellationToken);
            return updated is null ? NotFoundProblem(id) : Ok(updated);
        }
        catch (DuplicateEmailException ex)
        {
            return ConflictProblem(ex);
        }
    }

    /// <summary>Deletes an employee.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        return await employeeService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFoundProblem(id);
    }

    private ObjectResult NotFoundProblem(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Employee not found", detail: $"Employee with id {id} was not found.");

    private ObjectResult ConflictProblem(DuplicateEmailException ex)
    {
        logger.LogInformation("Conflict while saving employee: duplicate email");
        return Problem(statusCode: StatusCodes.Status409Conflict, title: "Duplicate email", detail: ex.Message);
    }
}

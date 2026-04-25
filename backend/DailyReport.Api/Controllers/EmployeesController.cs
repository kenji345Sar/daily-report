using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.Employees;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController(
    GetEmployeesUseCase getEmployeesUseCase,
    CreateEmployeeUseCase createEmployeeUseCase,
    UpdateEmployeeUseCase updateEmployeeUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EmployeeDto>>> GetAll([FromQuery] int? storeId)
    {
        return Ok(await getEmployeesUseCase.ExecuteAsync(storeId));
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeRequestDto dto)
    {
        var employee = await createEmployeeUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id = employee.Id }, employee);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, UpdateEmployeeRequestDto dto)
    {
        await updateEmployeeUseCase.ExecuteAsync(id, dto);
        return NoContent();
    }
}

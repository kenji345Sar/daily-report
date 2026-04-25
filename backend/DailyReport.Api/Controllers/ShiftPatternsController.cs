using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.ShiftPatterns;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/shift-patterns")]
public class ShiftPatternsController(
    GetShiftPatternsUseCase getShiftPatternsUseCase,
    CreateShiftPatternUseCase createShiftPatternUseCase,
    UpdateShiftPatternUseCase updateShiftPatternUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ShiftPatternDto>>> GetAll()
    {
        return Ok(await getShiftPatternsUseCase.ExecuteAsync());
    }

    [HttpPost]
    public async Task<ActionResult<ShiftPatternDto>> Create(CreateShiftPatternRequestDto dto)
    {
        var pattern = await createShiftPatternUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id = pattern.Id }, pattern);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, UpdateShiftPatternRequestDto dto)
    {
        await updateShiftPatternUseCase.ExecuteAsync(id, dto);
        return NoContent();
    }
}

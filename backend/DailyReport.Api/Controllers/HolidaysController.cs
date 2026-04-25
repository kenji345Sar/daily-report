using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.Holidays;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HolidaysController(
    GetHolidaysUseCase getHolidaysUseCase,
    CreateHolidayUseCase createHolidayUseCase,
    DeleteHolidayUseCase deleteHolidayUseCase) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<HolidayDto>>> GetAll([FromQuery] int year)
    {
        return Ok(await getHolidaysUseCase.ExecuteAsync(year));
    }

    [HttpPost]
    public async Task<ActionResult<HolidayDto>> Create(CreateHolidayRequestDto dto)
    {
        var holiday = await createHolidayUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { year = holiday.Date.Year }, holiday);
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> Delete(int id)
    {
        await deleteHolidayUseCase.ExecuteAsync(id);
        return NoContent();
    }
}

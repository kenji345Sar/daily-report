using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.Attendances;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttendancesController(
    CreateAttendanceUseCase createAttendanceUseCase,
    UpdateAttendanceUseCase updateAttendanceUseCase,
    GetAttendancesUseCase getAttendancesUseCase,
    GetMonthlyAttendanceSummaryUseCase getMonthlyAttendanceSummaryUseCase) : ControllerBase
{
    /// <summary>月次勤怠一覧</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetAll(
        [FromQuery] int employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        return Ok(await getAttendancesUseCase.ExecuteAsync(employeeId, year, month));
    }

    /// <summary>月次勤怠サマリー</summary>
    [HttpGet("summary")]
    public async Task<ActionResult<MonthlyAttendanceSummaryDto>> GetSummary(
        [FromQuery] int employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        return Ok(await getMonthlyAttendanceSummaryUseCase.ExecuteAsync(employeeId, year, month));
    }

    /// <summary>日報登録（出勤/欠勤/有給/明け）。夜勤の場合は明け休みポリシーを自動チェック。</summary>
    [HttpPost]
    public async Task<ActionResult<CreateAttendanceResultDto>> Create(CreateAttendanceRequestDto dto)
    {
        var result = await createAttendanceUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result);
    }

    /// <summary>日報修正</summary>
    [HttpPut("{id}")]
    public async Task<ActionResult> Update(int id, UpdateAttendanceRequestDto dto)
    {
        await updateAttendanceUseCase.ExecuteAsync(id, dto);
        return NoContent();
    }
}

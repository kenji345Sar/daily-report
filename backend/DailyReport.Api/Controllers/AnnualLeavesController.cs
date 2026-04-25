using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.AnnualLeaves;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/annual-leaves")]
public class AnnualLeavesController(
    GetAnnualLeavesUseCase getAnnualLeavesUseCase,
    CreateAnnualLeaveUseCase createAnnualLeaveUseCase,
    ApproveAnnualLeaveUseCase approveAnnualLeaveUseCase,
    RejectAnnualLeaveUseCase rejectAnnualLeaveUseCase,
    CancelAnnualLeaveUseCase cancelAnnualLeaveUseCase,
    GetMonthlyLeaveDaysUseCase getMonthlyLeaveDaysUseCase,
    GetEmployeeLeaveOverviewUseCase getEmployeeLeaveOverviewUseCase) : ControllerBase
{
    /// <summary>
    /// 1回で全部取得：残数・指定月の取得日数・付与予定・5日義務。
    /// </summary>
    [HttpGet("overview")]
    public async Task<ActionResult<EmployeeLeaveOverviewDto>> GetOverview(
        [FromQuery] int employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        var overview = await getEmployeeLeaveOverviewUseCase.ExecuteAsync(employeeId, year, month);
        return Ok(overview);
    }

    /// <summary>
    /// 指定月の有給取得日数サマリーを返す。
    /// 月跨ぎの休暇は按分して当月分のみ計算。土日祝を除外した営業日ベース。
    /// </summary>
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyLeaveSummaryDto>> GetMonthly(
        [FromQuery] int employeeId, [FromQuery] int year, [FromQuery] int month)
    {
        var summary = await getMonthlyLeaveDaysUseCase.ExecuteAsync(employeeId, year, month);
        return Ok(summary);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnnualLeaveDto>>> GetAll([FromQuery] int? employeeId)
    {
        var leaves = await getAnnualLeavesUseCase.ExecuteAsync(employeeId);
        return Ok(leaves);
    }

    [HttpPost]
    public async Task<ActionResult> Create(CreateAnnualLeaveRequestDto dto)
    {
        var id = await createAnnualLeaveUseCase.ExecuteAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id }, new { id });
    }

    [HttpPost("{id}/approve")]
    public async Task<ActionResult> Approve(int id)
    {
        await approveAnnualLeaveUseCase.ExecuteAsync(id);
        return NoContent();
    }

    [HttpPost("{id}/reject")]
    public async Task<ActionResult> Reject(int id)
    {
        await rejectAnnualLeaveUseCase.ExecuteAsync(id);
        return NoContent();
    }

    [HttpPost("{id}/cancel")]
    public async Task<ActionResult> Cancel(int id)
    {
        await cancelAnnualLeaveUseCase.ExecuteAsync(id);
        return NoContent();
    }
}

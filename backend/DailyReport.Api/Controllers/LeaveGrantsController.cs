using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.LeaveGrants;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/leave-grants")]
public class LeaveGrantsController(
    GrantLeaveUseCase grantLeaveUseCase,
    GetLeaveGrantsUseCase getLeaveGrantsUseCase) : ControllerBase
{
    /// <summary>
    /// 付与履歴・付与予定を取得。asOf に未来日を指定すると将来の付与予定も表示。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LeaveGrantDto>>> GetAll(
        [FromQuery] int employeeId, [FromQuery] DateTime? asOf)
    {
        var grants = await getLeaveGrantsUseCase.ExecuteAsync(employeeId, asOf);
        return Ok(grants);
    }

    /// <summary>
    /// 法定付与を実行。勤続年数に応じた未付与分を自動計算して一括付与。
    /// </summary>
    [HttpPost("execute")]
    public async Task<ActionResult<IReadOnlyList<LeaveGrantDto>>> Grant(
        [FromQuery] int employeeId, [FromQuery] DateTime? asOf)
    {
        var grants = await grantLeaveUseCase.ExecuteAsync(employeeId, asOf);
        return Ok(grants);
    }
}

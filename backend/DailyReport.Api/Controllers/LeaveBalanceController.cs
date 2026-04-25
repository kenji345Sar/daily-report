using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.LeaveBalance;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/leave-balance")]
public class LeaveBalanceController(
    GetLeaveBalanceUseCase getLeaveBalanceUseCase) : ControllerBase
{
    /// <summary>
    /// 有給残数サマリー取得。FIFO消化状況・5日取得義務チェック含む。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<LeaveBalanceDto>> Get([FromQuery] int employeeId)
    {
        var balance = await getLeaveBalanceUseCase.ExecuteAsync(employeeId);
        return Ok(balance);
    }
}

using Microsoft.AspNetCore.Mvc;
using DailyReport.Application.Dtos;
using DailyReport.Application.UseCases.Shifts;

namespace DailyReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ShiftsController(
    UpsertShiftUseCase upsertShiftUseCase,
    BulkUpsertShiftUseCase bulkUpsertShiftUseCase,
    GetMonthlyShiftTableUseCase getMonthlyShiftTableUseCase) : ControllerBase
{
    /// <summary>店舗×月のシフト表を取得</summary>
    [HttpGet("monthly")]
    public async Task<ActionResult<MonthlyShiftTableDto>> GetMonthly(
        [FromQuery] int storeId, [FromQuery] int year, [FromQuery] int month)
    {
        return Ok(await getMonthlyShiftTableUseCase.ExecuteAsync(storeId, year, month));
    }

    /// <summary>1件登録・更新（Upsert）</summary>
    [HttpPost]
    public async Task<ActionResult> Upsert(UpsertShiftRequestDto dto)
    {
        await upsertShiftUseCase.ExecuteAsync(dto);
        return NoContent();
    }

    /// <summary>一括登録</summary>
    [HttpPost("bulk")]
    public async Task<ActionResult> BulkUpsert(BulkUpsertShiftRequestDto dto)
    {
        await bulkUpsertShiftUseCase.ExecuteAsync(dto);
        return NoContent();
    }
}

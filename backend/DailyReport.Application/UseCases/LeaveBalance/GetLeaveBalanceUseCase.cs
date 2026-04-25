using DailyReport.Application.Dtos;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.LeaveBalance;

/// <summary>
/// 有給残数取得ユースケース。FIFO消化状況・5日取得義務チェック含む。
/// </summary>
public class GetLeaveBalanceUseCase(
    IEmployeeRepository employeeRepository,
    ILeaveGrantRepository grantRepository,
    IAnnualLeaveRepository leaveRepository)
{
    public async Task<LeaveBalanceDto> ExecuteAsync(int employeeId)
    {
        var now = DateTime.UtcNow;

        var employee = await employeeRepository.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        var activeGrants = await grantRepository.GetActiveGrantsAsync(employeeId, now);
        var allGrants = await grantRepository.GetByEmployeeIdAsync(employeeId);
        var leaves = await leaveRepository.GetByEmployeeIdAsync(employeeId);

        var totalGranted = activeGrants.Sum(g => g.GrantedDays);
        var totalUsed = activeGrants.Sum(g => g.UsedDays);
        var remaining = LeaveBalanceService.CalculateRemainingDays(activeGrants);

        // 時間休使用状況（直近の付与期間で計算）
        var latestGrant = allGrants.OrderByDescending(g => g.GrantDate).FirstOrDefault();
        var hourlyUsedDays = 0m;
        var hourlyRemainingDays = LeaveBalanceService.MaxHourlyLeaveDaysPerYear;

        FiveDayObligationDto obligationDto;

        if (latestGrant != null)
        {
            var grantEnd = latestGrant.GrantDate.AddYears(1).AddDays(-1);
            hourlyUsedDays = LeaveBalanceService.CalculateHourlyLeaveUsedDays(
                leaves, latestGrant.GrantDate, grantEnd);
            hourlyRemainingDays = Math.Max(0, LeaveBalanceService.MaxHourlyLeaveDaysPerYear - hourlyUsedDays);

            var obligation = LeaveBalanceService.CheckFiveDayObligation(latestGrant, leaves, now);
            obligationDto = new FiveDayObligationDto(
                obligation.IsSubject,
                obligation.GrantedDays,
                obligation.UsedDaysInPeriod,
                obligation.RequiredDays,
                obligation.RemainingToFulfill,
                obligation.DeadlineDate,
                obligation.IsFulfilled,
                FormatObligationMessage(obligation)
            );
        }
        else
        {
            obligationDto = new FiveDayObligationDto(
                false, 0, 0, 0, 0, now, true, "付与記録がありません。");
        }

        var grantDtos = activeGrants.Select(g => new LeaveGrantDto(
            g.Id, g.EmployeeId, g.GrantDate, g.ExpiryDate,
            g.GrantedDays, g.UsedDays, g.RemainingDays,
            g.ServiceMonths, true, false, g.CreatedAt
        )).ToList();

        return new LeaveBalanceDto(
            employee.Id,
            employee.Name,
            totalGranted,
            totalUsed,
            remaining,
            hourlyUsedDays,
            hourlyRemainingDays,
            grantDtos,
            obligationDto
        );
    }

    private static string FormatObligationMessage(FiveDayObligationResult result)
    {
        if (!result.IsSubject)
            return "年10日未満の付与のため、5日取得義務の対象外です。";
        if (result.IsFulfilled)
            return $"5日取得義務を達成済みです（取得済み: {result.UsedDaysInPeriod}日）。";

        return $"5日取得義務の未達です。期限{result.DeadlineDate:yyyy/MM/dd}までにあと{result.RemainingToFulfill}日の取得が必要です。";
    }
}

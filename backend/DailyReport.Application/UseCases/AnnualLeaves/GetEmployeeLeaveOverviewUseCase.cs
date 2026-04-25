using DailyReport.Application.Dtos;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.StoreAggregate;

namespace DailyReport.Application.UseCases.AnnualLeaves;

/// <summary>
/// ある社員の指定月の有給概要を1回で全部返すユースケース。
/// ドメインサービス・ドメインポリシーに処理を委譲し、結果をDTOに組み立てる。
/// </summary>
public class GetEmployeeLeaveOverviewUseCase(
    IEmployeeRepository employeeRepository,
    IStoreRepository storeRepository,
    ILeaveGrantRepository grantRepository,
    IAnnualLeaveRepository leaveRepository,
    IHolidayRepository holidayRepository)
{
    public async Task<EmployeeLeaveOverviewDto> ExecuteAsync(int employeeId, int year, int month)
    {
        var now = DateTime.UtcNow;

        var employee = await employeeRepository.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        var store = await storeRepository.GetByIdAsync(employee.StoreId);

        // --- 付与・残数（ドメインサービス） ---
        var activeGrants = await grantRepository.GetActiveGrantsAsync(employeeId, now);
        var allGrants = await grantRepository.GetByEmployeeIdAsync(employeeId);
        var totalGranted = activeGrants.Sum(g => g.GrantedDays);
        var totalUsed = activeGrants.Sum(g => g.UsedDays);
        var remaining = LeaveBalanceService.CalculateRemainingDays(activeGrants);

        // --- 指定月の取得日数（ドメインサービス: BusinessDayCalculator） ---
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var holidays = await holidayRepository.GetByRangeAsync(monthStart, monthEnd);
        var holidaySet = holidays.Select(h => h.Date).ToHashSet() as IReadOnlySet<DateTime>;
        var businessDaysInMonth = BusinessDayCalculator.CountBusinessDays(monthStart, monthEnd, holidaySet);

        var allLeaves = await leaveRepository.GetByEmployeeIdAsync(employeeId);
        var relevantLeaves = allLeaves
            .Where(l => l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
            .Where(l => l.StartDate.Date <= monthEnd && l.EndDate.Date >= monthStart)
            .ToList();

        var monthlyDetails = relevantLeaves.Select(l =>
        {
            var daysInMonth = l.CalculateDaysInPeriod(monthStart, monthEnd, holidaySet);
            return new MonthlyLeaveDetailDto(
                l.Id, l.StartDate, l.EndDate,
                GetLeaveTypeName(l.LeaveType), GetStatusName(l.Status),
                l.Reason, l.Days, daysInMonth);
        }).Where(d => d.DaysInMonth > 0).ToList();

        // --- 指定月に付与予定があるか（ドメインポリシー） ---
        var scheduledInfo = LeaveGrantPolicy.FindScheduledGrantInMonth(
            employee.HireDate, employee.GrantBasis, year, month, allGrants);

        LeaveGrantScheduleDto? scheduledGrant = scheduledInfo.HasValue
            ? new LeaveGrantScheduleDto(
                scheduledInfo.Value.GrantDate,
                scheduledInfo.Value.GrantDate.AddYears(2),
                scheduledInfo.Value.Days,
                scheduledInfo.Value.ServiceMonths,
                allGrants.Any(g => g.GrantDate.Date == scheduledInfo.Value.GrantDate.Date))
            : null;

        // --- 5日取得義務・時間休（ドメインサービス） ---
        var latestGrant = allGrants.OrderByDescending(g => g.GrantDate).FirstOrDefault();
        FiveDayObligationDto obligationDto;
        decimal hourlyUsedDays = 0;
        decimal hourlyRemainingDays = LeaveBalanceService.MaxHourlyLeaveDaysPerYear;

        if (latestGrant != null)
        {
            var grantEnd = latestGrant.GrantDate.AddYears(1).AddDays(-1);
            hourlyUsedDays = LeaveBalanceService.CalculateHourlyLeaveUsedDays(allLeaves, latestGrant.GrantDate, grantEnd);
            hourlyRemainingDays = Math.Max(0, LeaveBalanceService.MaxHourlyLeaveDaysPerYear - hourlyUsedDays);

            var obligation = LeaveBalanceService.CheckFiveDayObligation(latestGrant, allLeaves, now);
            obligationDto = new FiveDayObligationDto(
                obligation.IsSubject, obligation.GrantedDays,
                obligation.UsedDaysInPeriod, obligation.RequiredDays,
                obligation.RemainingToFulfill, obligation.DeadlineDate,
                obligation.IsFulfilled, FormatMessage(obligation));
        }
        else
        {
            obligationDto = new FiveDayObligationDto(false, 0, 0, 0, 0, now, true, "付与記録がありません。");
        }

        return new EmployeeLeaveOverviewDto(
            employee.Id, employee.Name, store?.Name ?? "不明", employee.HireDate,
            employee.GrantBasis == GrantBasis.EntryDate ? "入社日基準" : "一斉付与基準",
            totalGranted, totalUsed, remaining,
            year, month, monthlyDetails.Sum(d => d.DaysInMonth), businessDaysInMonth, monthlyDetails,
            scheduledGrant, obligationDto, hourlyUsedDays, hourlyRemainingDays);
    }

    private static string GetLeaveTypeName(LeaveType t) => t switch
    {
        LeaveType.FullDay => "全日", LeaveType.HalfDayAm => "午前半休",
        LeaveType.HalfDayPm => "午後半休", LeaveType.Hourly => "時間休", _ => "不明"
    };

    private static string GetStatusName(LeaveStatus s) => s switch
    {
        LeaveStatus.Pending => "申請中", LeaveStatus.Approved => "承認済み",
        LeaveStatus.Rejected => "却下", LeaveStatus.Cancelled => "取消", _ => "不明"
    };

    private static string FormatMessage(FiveDayObligationResult r) =>
        !r.IsSubject ? "年10日未満の付与のため、5日取得義務の対象外です。" :
        r.IsFulfilled ? $"5日取得義務を達成済みです（取得済み: {r.UsedDaysInPeriod}日）。" :
        $"5日取得義務の未達です。期限{r.DeadlineDate:yyyy/MM/dd}までにあと{r.RemainingToFulfill}日の取得が必要です。";
}

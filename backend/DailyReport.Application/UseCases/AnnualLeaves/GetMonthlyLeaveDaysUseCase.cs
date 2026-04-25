using DailyReport.Application.Dtos;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;
using DailyReport.Domain.Shared.Holiday;
using DailyReport.Domain.Shared.Services;

namespace DailyReport.Application.UseCases.AnnualLeaves;

public class GetMonthlyLeaveDaysUseCase(
    IAnnualLeaveRepository leaveRepository,
    IEmployeeRepository employeeRepository,
    ILeaveGrantRepository grantRepository,
    IHolidayRepository holidayRepository)
{
    public async Task<MonthlyLeaveSummaryDto> ExecuteAsync(int employeeId, int year, int month)
    {
        var now = DateTime.UtcNow;

        var employee = await employeeRepository.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        // 付与から残数を計算
        var activeGrants = await grantRepository.GetActiveGrantsAsync(employeeId, now);
        var totalGranted = activeGrants.Sum(g => g.GrantedDays);
        var totalUsed = activeGrants.Sum(g => g.UsedDays);
        var remaining = LeaveBalanceService.CalculateRemainingDays(activeGrants);

        // 対象月の範囲
        var monthStart = new DateTime(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        // 祝日取得
        var holidays = await holidayRepository.GetByRangeAsync(monthStart, monthEnd);
        var holidaySet = holidays.Select(h => h.Date).ToHashSet() as IReadOnlySet<DateTime>;

        // 対象月の営業日数
        var businessDaysInMonth = BusinessDayCalculator.CountBusinessDays(monthStart, monthEnd, holidaySet);

        // 対象月に重なる休暇を取得（申請中＋承認済み）
        var allLeaves = await leaveRepository.GetByEmployeeIdAsync(employeeId);
        var relevantLeaves = allLeaves
            .Where(l => l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
            .Where(l => l.StartDate.Date <= monthEnd && l.EndDate.Date >= monthStart)
            .ToList();

        var details = relevantLeaves.Select(l =>
        {
            var daysInMonth = l.CalculateDaysInPeriod(monthStart, monthEnd, holidaySet);
            return new MonthlyLeaveDetailDto(
                l.Id,
                l.StartDate,
                l.EndDate,
                GetLeaveTypeName(l.LeaveType),
                GetStatusName(l.Status),
                l.Reason,
                l.Days,
                daysInMonth
            );
        }).Where(d => d.DaysInMonth > 0).ToList();

        var monthlyLeaveDays = details.Sum(d => d.DaysInMonth);

        return new MonthlyLeaveSummaryDto(
            employee.Id,
            employee.Name,
            year,
            month,
            totalGranted,
            totalUsed,
            remaining,
            monthlyLeaveDays,
            businessDaysInMonth,
            details
        );
    }

    private static string GetLeaveTypeName(LeaveType type) => type switch
    {
        LeaveType.FullDay => "全日",
        LeaveType.HalfDayAm => "午前半休",
        LeaveType.HalfDayPm => "午後半休",
        LeaveType.Hourly => "時間休",
        _ => "不明"
    };

    private static string GetStatusName(LeaveStatus status) => status switch
    {
        LeaveStatus.Pending => "申請中",
        LeaveStatus.Approved => "承認済み",
        LeaveStatus.Rejected => "却下",
        LeaveStatus.Cancelled => "取消",
        _ => "不明"
    };
}

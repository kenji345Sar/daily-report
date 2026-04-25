using DailyReport.Application.Dtos;
using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;

namespace DailyReport.Application.UseCases.AnnualLeaves;

public class GetAnnualLeavesUseCase(IAnnualLeaveRepository leaveRepository, IEmployeeRepository employeeRepository)
{
    public async Task<IReadOnlyList<AnnualLeaveDto>> ExecuteAsync(int? employeeId)
    {
        var leaves = employeeId.HasValue
            ? await leaveRepository.GetByEmployeeIdAsync(employeeId.Value)
            : await leaveRepository.GetAllAsync();

        var employees = await employeeRepository.GetAllAsync();
        var employeeMap = employees.ToDictionary(e => e.Id, e => e.Name);

        return leaves.Select(l => new AnnualLeaveDto(
            l.Id,
            l.EmployeeId,
            employeeMap.GetValueOrDefault(l.EmployeeId, "不明"),
            l.StartDate,
            l.EndDate,
            (int)l.LeaveType,
            GetLeaveTypeName(l.LeaveType),
            (int)l.Status,
            GetStatusName(l.Status),
            l.Reason,
            l.Days,
            l.Hours,
            l.CreatedAt,
            l.ApprovedAt
        )).ToList();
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

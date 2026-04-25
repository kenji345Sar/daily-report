namespace DailyReport.Application.Dtos;

public record MonthlyLeaveSummaryDto(
    int EmployeeId,
    string EmployeeName,
    int Year,
    int Month,
    decimal TotalLeaveDays,
    decimal UsedLeaveDaysTotal,
    decimal RemainingLeaveDays,
    decimal MonthlyLeaveDays,
    int BusinessDaysInMonth,
    IReadOnlyList<MonthlyLeaveDetailDto> Details
);

public record MonthlyLeaveDetailDto(
    int LeaveId,
    DateTime StartDate,
    DateTime EndDate,
    string LeaveTypeName,
    string StatusName,
    string Reason,
    decimal OriginalDays,
    decimal DaysInMonth
);

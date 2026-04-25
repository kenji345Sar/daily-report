namespace DailyReport.Application.Dtos;

public record LeaveBalanceDto(
    int EmployeeId,
    string EmployeeName,
    decimal TotalGrantedDays,
    decimal TotalUsedDays,
    decimal RemainingDays,
    decimal HourlyLeaveUsedDays,
    decimal HourlyLeaveRemainingDays,
    IReadOnlyList<LeaveGrantDto> ActiveGrants,
    FiveDayObligationDto FiveDayObligation
);

public record FiveDayObligationDto(
    bool IsSubject,
    decimal GrantedDays,
    decimal UsedDaysInPeriod,
    decimal RequiredDays,
    decimal RemainingToFulfill,
    DateTime DeadlineDate,
    bool IsFulfilled,
    string Message
);

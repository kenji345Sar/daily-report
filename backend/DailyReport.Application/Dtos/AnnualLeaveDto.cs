namespace DailyReport.Application.Dtos;

public record AnnualLeaveDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    DateTime StartDate,
    DateTime EndDate,
    int LeaveType,
    string LeaveTypeName,
    int Status,
    string StatusName,
    string Reason,
    decimal Days,
    decimal? Hours,
    DateTime CreatedAt,
    DateTime? ApprovedAt
);

public record CreateAnnualLeaveRequestDto(
    int EmployeeId,
    DateTime StartDate,
    DateTime EndDate,
    int LeaveType,
    string Reason,
    decimal? Hours
);

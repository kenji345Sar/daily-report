namespace DailyReport.Application.Dtos;

public record LeaveGrantDto(
    int Id,
    int EmployeeId,
    DateTime GrantDate,
    DateTime ExpiryDate,
    decimal GrantedDays,
    decimal UsedDays,
    decimal RemainingDays,
    int ServiceMonths,
    bool IsActive,
    bool IsScheduled,
    DateTime CreatedAt
);

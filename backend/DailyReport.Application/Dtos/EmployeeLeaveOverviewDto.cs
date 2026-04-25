namespace DailyReport.Application.Dtos;

/// <summary>
/// ある社員の有給休暇の全体像を1回で返すDTO。
/// </summary>
public record EmployeeLeaveOverviewDto(
    // --- 従業員情報 ---
    int EmployeeId,
    string EmployeeName,
    string StoreName,
    DateTime HireDate,
    string GrantBasisName,

    // --- 現在の残数 ---
    decimal TotalGrantedDays,
    decimal TotalUsedDays,
    decimal RemainingDays,

    // --- 指定月の情報 ---
    int TargetYear,
    int TargetMonth,
    decimal MonthlyLeaveDays,
    int BusinessDaysInMonth,
    IReadOnlyList<MonthlyLeaveDetailDto> MonthlyDetails,

    // --- 指定月に付与があるか ---
    LeaveGrantScheduleDto? ScheduledGrant,

    // --- 5日取得義務 ---
    FiveDayObligationDto FiveDayObligation,

    // --- 時間休使用状況 ---
    decimal HourlyLeaveUsedDays,
    decimal HourlyLeaveRemainingDays
);

/// <summary>
/// 指定月に付与予定がある場合の情報。
/// </summary>
public record LeaveGrantScheduleDto(
    DateTime GrantDate,
    DateTime ExpiryDate,
    decimal GrantedDays,
    int ServiceMonths,
    bool IsAlreadyGranted
);

namespace DailyReport.Application.Dtos;

public record ShiftAssignmentDto(
    int Id, int EmployeeId, string EmployeeName,
    DateTime Date, int? ShiftPatternId, string ShiftPatternName,
    string? StartTime, string? EndTime, decimal? WorkingHours,
    string Note
);

/// <summary>1件ずつ登録・更新（Upsert）</summary>
public record UpsertShiftRequestDto(
    int EmployeeId, DateTime Date, int? ShiftPatternId, string Note
);

/// <summary>月間シフトを一括登録</summary>
public record BulkUpsertShiftRequestDto(
    IReadOnlyList<UpsertShiftRequestDto> Shifts
);

/// <summary>店舗×月のシフト表</summary>
public record MonthlyShiftTableDto(
    int StoreId, string StoreName, int Year, int Month,
    IReadOnlyList<ShiftEmployeeRowDto> Rows
);

public record ShiftEmployeeRowDto(
    int EmployeeId, string EmployeeName,
    IReadOnlyList<ShiftDayCellDto> Days
);

public record ShiftDayCellDto(
    DateTime Date, int? ShiftPatternId, string ShiftPatternCode,
    string? StartTime, string? EndTime, string Note
);

namespace DailyReport.Application.Dtos;

public record AttendanceRecordDto(
    int Id, int EmployeeId, string EmployeeName,
    DateTime Date, int Status, string StatusName,
    string? ClockIn, string? ClockOut, bool IsOvernight,
    int BreakMinutes, decimal ActualWorkingHours,
    int LateMinutes, int EarlyLeaveMinutes, int OvertimeMinutes,
    string WorkDescription, string Note,
    DateTime CreatedAt, DateTime UpdatedAt
);

public record CreateAttendanceRequestDto(
    int EmployeeId, DateTime Date,
    string? ClockIn, string? ClockOut,
    int BreakMinutes, int Status,
    string WorkDescription, string Note
);

public record UpdateAttendanceRequestDto(
    string? ClockIn, string? ClockOut,
    int BreakMinutes, int Status,
    string WorkDescription, string Note
);

/// <summary>勤怠登録レスポンス（明け休み警告含む）</summary>
public record CreateAttendanceResultDto(
    int Id,
    OvernightRestInfoDto? OvernightRest
);

public record OvernightRestInfoDto(
    int Level,
    string LevelName,
    string Message,
    bool RequiresNextDayRest,
    bool IsWarning,
    DateTime? NextDay,
    bool NextDayRestAutoRegistered
);

/// <summary>月次勤怠サマリー</summary>
public record MonthlyAttendanceSummaryDto(
    int EmployeeId, string EmployeeName,
    int Year, int Month,
    int WorkingDays, int PresentDays, int AbsentDays, int PaidLeaveDays, int NightShiftRestDays,
    decimal TotalWorkingHours, decimal ScheduledWorkingHours,
    int TotalLateMinutes, int TotalEarlyLeaveMinutes, int TotalOvertimeMinutes,
    int LateDayCount, int EarlyLeaveDayCount, int OvertimeDayCount
);

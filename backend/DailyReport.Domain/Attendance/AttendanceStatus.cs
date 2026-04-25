namespace DailyReport.Domain.AttendanceAggregate;

public enum AttendanceStatus
{
    /// <summary>出勤</summary>
    Present = 0,

    /// <summary>欠勤</summary>
    Absent = 1,

    /// <summary>有給休暇</summary>
    PaidLeave = 2,

    /// <summary>遅刻</summary>
    Late = 3,

    /// <summary>早退</summary>
    EarlyLeave = 4,

    /// <summary>明け休み（夜勤翌日の法定休み。有給でも公休でもない）</summary>
    NightShiftRest = 5
}

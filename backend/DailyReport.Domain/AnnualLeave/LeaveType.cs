namespace DailyReport.Domain.AnnualLeaveAggregate;

/// <summary>
/// 休暇種別。
/// </summary>
public enum LeaveType
{
    /// <summary>全日</summary>
    FullDay = 0,

    /// <summary>午前半休</summary>
    HalfDayAm = 1,

    /// <summary>午後半休</summary>
    HalfDayPm = 2,

    /// <summary>時間休（年5日分まで）</summary>
    Hourly = 3
}

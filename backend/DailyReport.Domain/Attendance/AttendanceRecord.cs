namespace DailyReport.Domain.AttendanceAggregate;

/// <summary>
/// 勤怠記録（日報）。出退勤の実績を記録し、シフトとの差異を検出する。
///
/// 【業務ルール】
///   - 出勤時刻・退勤時刻は必須（欠勤の場合は status = Absent）
///   - 実働時間 = (退勤 - 出勤) - 休憩
///   - 退勤 < 出勤の場合は日跨ぎ（翌日退勤）として計算
///   - シフトとの差異（遅刻/早退/残業）は自動計算
///   - 業務内容は任意
/// </summary>
public class AttendanceRecord
{
    public int Id { get; private set; }
    public int EmployeeId { get; private set; }
    public DateTime Date { get; private set; }
    public AttendanceStatus Status { get; private set; }

    /// <summary>出勤時刻</summary>
    public TimeOnly? ClockIn { get; private set; }

    /// <summary>退勤時刻</summary>
    public TimeOnly? ClockOut { get; private set; }

    /// <summary>日跨ぎ（退勤が翌日）</summary>
    public bool IsOvernight { get; private set; }

    /// <summary>休憩時間（分）</summary>
    public int BreakMinutes { get; private set; }

    /// <summary>実働時間（時間）</summary>
    public decimal ActualWorkingHours { get; private set; }

    /// <summary>遅刻（分）</summary>
    public int LateMinutes { get; private set; }

    /// <summary>早退（分）</summary>
    public int EarlyLeaveMinutes { get; private set; }

    /// <summary>残業（分）</summary>
    public int OvertimeMinutes { get; private set; }

    /// <summary>業務内容</summary>
    public string WorkDescription { get; private set; } = string.Empty;

    /// <summary>備考</summary>
    public string Note { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private AttendanceRecord() { }

    /// <summary>出勤記録を作成（日跨ぎ対応）</summary>
    public static AttendanceRecord CreatePresent(
        int employeeId, DateTime date,
        TimeOnly clockIn, TimeOnly clockOut, int breakMinutes,
        string workDescription, string note, DateTime now)
    {
        var isOvernight = clockOut <= clockIn;
        var totalMinutes = CalcTotalMinutes(clockIn, clockOut, isOvernight);
        var actualHours = CalcActualHours(totalMinutes, breakMinutes);

        return new AttendanceRecord
        {
            EmployeeId = employeeId,
            Date = date.Date,
            Status = AttendanceStatus.Present,
            ClockIn = clockIn,
            ClockOut = clockOut,
            IsOvernight = isOvernight,
            BreakMinutes = breakMinutes,
            ActualWorkingHours = actualHours,
            WorkDescription = workDescription,
            Note = note,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    /// <summary>欠勤記録を作成</summary>
    public static AttendanceRecord CreateAbsent(
        int employeeId, DateTime date, string note, DateTime now)
    {
        return new AttendanceRecord
        {
            EmployeeId = employeeId,
            Date = date.Date,
            Status = AttendanceStatus.Absent,
            BreakMinutes = 0,
            ActualWorkingHours = 0,
            WorkDescription = string.Empty,
            Note = note,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    /// <summary>
    /// シフトとの差異を計算して設定する（日跨ぎ対応）。
    /// </summary>
    public void CalculateDifference(TimeOnly shiftStart, TimeOnly shiftEnd)
    {
        if (Status != AttendanceStatus.Present || ClockIn == null || ClockOut == null)
        {
            LateMinutes = 0;
            EarlyLeaveMinutes = 0;
            OvertimeMinutes = 0;
            return;
        }

        var shiftOvernight = shiftEnd <= shiftStart;

        // 分単位に変換（日跨ぎの場合は +24h）
        var inMin = ClockIn.Value.ToTimeSpan().TotalMinutes;
        var outMin = ClockOut.Value.ToTimeSpan().TotalMinutes;
        if (IsOvernight) outMin += 24 * 60;

        var shiftStartMin = shiftStart.ToTimeSpan().TotalMinutes;
        var shiftEndMin = shiftEnd.ToTimeSpan().TotalMinutes;
        if (shiftOvernight) shiftEndMin += 24 * 60;

        // 遅刻：出勤がシフト開始より遅い
        LateMinutes = inMin > shiftStartMin ? (int)(inMin - shiftStartMin) : 0;

        // 早退：退勤がシフト終了より早い
        EarlyLeaveMinutes = outMin < shiftEndMin ? (int)(shiftEndMin - outMin) : 0;

        // 残業：退勤がシフト終了より遅い
        OvertimeMinutes = outMin > shiftEndMin ? (int)(outMin - shiftEndMin) : 0;
    }

    public void Update(
        TimeOnly? clockIn, TimeOnly? clockOut, int breakMinutes,
        AttendanceStatus status, string workDescription, string note, DateTime now)
    {
        ClockIn = clockIn;
        ClockOut = clockOut;
        BreakMinutes = breakMinutes;
        Status = status;
        WorkDescription = workDescription;
        Note = note;
        UpdatedAt = now;

        if (status == AttendanceStatus.Present && clockIn.HasValue && clockOut.HasValue)
        {
            IsOvernight = clockOut.Value <= clockIn.Value;
            var totalMinutes = CalcTotalMinutes(clockIn.Value, clockOut.Value, IsOvernight);
            ActualWorkingHours = CalcActualHours(totalMinutes, breakMinutes);
        }
        else
        {
            IsOvernight = false;
            ActualWorkingHours = 0;
        }
    }

    private static double CalcTotalMinutes(TimeOnly clockIn, TimeOnly clockOut, bool isOvernight)
    {
        var diff = clockOut.ToTimeSpan() - clockIn.ToTimeSpan();
        if (isOvernight) diff = diff.Add(TimeSpan.FromHours(24));
        return diff.TotalMinutes;
    }

    private static decimal CalcActualHours(double totalMinutes, int breakMinutes)
    {
        return Math.Round((decimal)(totalMinutes - breakMinutes) / 60m, 2);
    }
}

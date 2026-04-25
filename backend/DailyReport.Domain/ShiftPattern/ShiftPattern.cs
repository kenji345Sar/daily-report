namespace DailyReport.Domain.ShiftPatternAggregate;

/// <summary>
/// シフトパターン。早番/遅番/夜勤などの勤務パターン定義。
///
/// 【業務ルール】
///   - パターン名は必須
///   - 開始時刻・終了時刻・休憩時間を定義
///   - 実働時間 = (終了 - 開始) - 休憩
///   - 夜勤など日跨ぎの場合は終了時刻 < 開始時刻になりうる
/// </summary>
public class ShiftPattern
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;

    /// <summary>開始時刻（例：09:00）</summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>終了時刻（例：18:00）</summary>
    public TimeOnly EndTime { get; private set; }

    /// <summary>休憩時間（分）</summary>
    public int BreakMinutes { get; private set; }

    /// <summary>実働時間（時間）</summary>
    public decimal WorkingHours { get; private set; }

    /// <summary>表示色（カレンダー用、例：#FF6B6B）</summary>
    public string Color { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private ShiftPattern() { }

    public static ShiftPattern Create(
        string name, string code, TimeOnly startTime, TimeOnly endTime,
        int breakMinutes, string color, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("パターン名は必須です。");
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("パターンコードは必須です。");
        if (breakMinutes < 0)
            throw new ArgumentException("休憩時間は0以上である必要があります。");

        var workingHours = CalculateWorkingHours(startTime, endTime, breakMinutes);

        return new ShiftPattern
        {
            Name = name,
            Code = code,
            StartTime = startTime,
            EndTime = endTime,
            BreakMinutes = breakMinutes,
            WorkingHours = workingHours,
            Color = color,
            IsActive = true,
            CreatedAt = now
        };
    }

    public void Update(string name, string code, TimeOnly startTime, TimeOnly endTime,
        int breakMinutes, string color)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("パターン名は必須です。");

        Name = name;
        Code = code;
        StartTime = startTime;
        EndTime = endTime;
        BreakMinutes = breakMinutes;
        WorkingHours = CalculateWorkingHours(startTime, endTime, breakMinutes);
        Color = color;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    private static decimal CalculateWorkingHours(TimeOnly start, TimeOnly end, int breakMinutes)
    {
        var totalMinutes = end > start
            ? (end.ToTimeSpan() - start.ToTimeSpan()).TotalMinutes
            : (TimeSpan.FromHours(24) - start.ToTimeSpan() + end.ToTimeSpan()).TotalMinutes;

        var workMinutes = totalMinutes - breakMinutes;
        return Math.Round((decimal)workMinutes / 60m, 2);
    }
}

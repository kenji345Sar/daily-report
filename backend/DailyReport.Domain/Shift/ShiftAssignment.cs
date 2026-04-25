namespace DailyReport.Domain.ShiftAggregate;

/// <summary>
/// シフト割当。従業員×日付×シフトパターンの組み合わせ。
///
/// 【業務ルール】
///   - 同一従業員の同一日付に複数シフトは不可
///   - 「休み」はシフトパターンIDをnullにして表現
/// </summary>
public class ShiftAssignment
{
    public int Id { get; private set; }
    public int EmployeeId { get; private set; }
    public DateTime Date { get; private set; }

    /// <summary>シフトパターンID（nullの場合は「休み」）</summary>
    public int? ShiftPatternId { get; private set; }

    /// <summary>メモ（引き継ぎ事項など）</summary>
    public string Note { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private ShiftAssignment() { }

    public static ShiftAssignment Create(int employeeId, DateTime date, int? shiftPatternId, string note, DateTime now)
    {
        if (employeeId <= 0)
            throw new ArgumentException("従業員IDは必須です。");

        return new ShiftAssignment
        {
            EmployeeId = employeeId,
            Date = date.Date,
            ShiftPatternId = shiftPatternId,
            Note = note,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Update(int? shiftPatternId, string note, DateTime now)
    {
        ShiftPatternId = shiftPatternId;
        Note = note;
        UpdatedAt = now;
    }
}

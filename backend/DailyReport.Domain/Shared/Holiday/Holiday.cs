namespace DailyReport.Domain.Shared.Holiday;

/// <summary>
/// 祝日。営業日計算で除外するための祝日マスタ。
///
/// 【業務ルール】
///   - 日付は必須かつ一意
///   - 名称は必須（例：「元日」「成人の日」）
/// </summary>
public class Holiday
{
    public int Id { get; private set; }
    public DateTime Date { get; private set; }
    public string Name { get; private set; } = string.Empty;

    private Holiday() { }

    public static Holiday Create(DateTime date, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("祝日名は必須です。");

        return new Holiday
        {
            Date = date.Date,
            Name = name
        };
    }
}

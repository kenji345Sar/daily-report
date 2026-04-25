namespace DailyReport.Domain.AttendanceAggregate;

/// <summary>
/// 夜勤明け休みポリシー。日跨ぎ勤務後の翌日勤務制限ルール。
///
/// 【ルール】
///   - 退勤が翌日の「軽微閾値」以前 → 翌日勤務OK（短時間の日跨ぎ）
///   - 退勤が「軽微閾値」超〜「明け休み閾値」未満 → 警告（翌日勤務は推奨しない）
///   - 退勤が「明け休み閾値」以降 → 翌日は明け休み必須
///
/// 【明け休み】
///   - 有給休暇でも公休でもない「明け」という独自の休み区分
///   - 労働者の健康確保のための勤務間インターバル
///
/// 【デフォルト閾値】
///   - 軽微閾値: 00:30（深夜0時30分まで → 翌日勤務OK）
///   - 明け休み閾値: 05:00（早朝5時以降まで勤務 → 翌日は明け休み）
/// </summary>
public class OvernightRestPolicy
{
    /// <summary>これ以前の退勤は「軽微な日跨ぎ」→ 翌日勤務OK</summary>
    public TimeOnly MinorThreshold { get; }

    /// <summary>これ以降の退勤は「明け休み必須」</summary>
    public TimeOnly MandatoryRestThreshold { get; }

    public OvernightRestPolicy(TimeOnly? minorThreshold = null, TimeOnly? mandatoryRestThreshold = null)
    {
        MinorThreshold = minorThreshold ?? new TimeOnly(0, 30);
        MandatoryRestThreshold = mandatoryRestThreshold ?? new TimeOnly(5, 0);
    }

    /// <summary>
    /// 日跨ぎ勤務の翌日に対する判定を行う。
    /// </summary>
    public OvernightRestResult Evaluate(TimeOnly clockIn, TimeOnly clockOut, bool isOvernight)
    {
        if (!isOvernight)
            return OvernightRestResult.NotApplicable();

        // 翌日の退勤時刻で判定
        if (clockOut <= MinorThreshold)
            return OvernightRestResult.Ok(clockOut,
                $"退勤{clockOut:HH:mm}は軽微な日跨ぎ（{MinorThreshold:HH:mm}以前）のため、翌日勤務可能です。");

        if (clockOut < MandatoryRestThreshold)
            return OvernightRestResult.Warning(clockOut,
                $"退勤{clockOut:HH:mm}は{MinorThreshold:HH:mm}を超えています。翌日は休みを推奨します。");

        return OvernightRestResult.MandatoryRest(clockOut,
            $"退勤{clockOut:HH:mm}は{MandatoryRestThreshold:HH:mm}以降のため、翌日は明け休みが必要です。");
    }
}

public enum OvernightRestLevel
{
    /// <summary>日跨ぎでない</summary>
    NotApplicable = 0,

    /// <summary>軽微な日跨ぎ → 翌日勤務OK</summary>
    Ok = 1,

    /// <summary>翌日休み推奨（警告）</summary>
    Warning = 2,

    /// <summary>翌日明け休み必須</summary>
    MandatoryRest = 3
}

public record OvernightRestResult(
    OvernightRestLevel Level,
    TimeOnly? ClockOut,
    string Message,
    bool RequiresNextDayRest,
    bool IsWarning)
{
    public static OvernightRestResult NotApplicable() =>
        new(OvernightRestLevel.NotApplicable, null, "", false, false);

    public static OvernightRestResult Ok(TimeOnly clockOut, string message) =>
        new(OvernightRestLevel.Ok, clockOut, message, false, false);

    public static OvernightRestResult Warning(TimeOnly clockOut, string message) =>
        new(OvernightRestLevel.Warning, clockOut, message, false, true);

    public static OvernightRestResult MandatoryRest(TimeOnly clockOut, string message) =>
        new(OvernightRestLevel.MandatoryRest, clockOut, message, true, false);
}

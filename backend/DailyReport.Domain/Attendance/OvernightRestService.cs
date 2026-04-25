namespace DailyReport.Domain.AttendanceAggregate;

/// <summary>
/// 夜勤明け休みドメインサービス。
/// 勤怠記録の日跨ぎ状態を評価し、翌日の明け休みレコードを生成する。
///
/// 【責務】
///   - OvernightRestPolicy による判定
///   - 翌日の既存勤怠との整合性チェック
///   - 明け休みレコードの生成
/// </summary>
public class OvernightRestService
{
    private readonly OvernightRestPolicy _policy;

    public OvernightRestService(OvernightRestPolicy? policy = null)
    {
        _policy = policy ?? new OvernightRestPolicy();
    }

    /// <summary>
    /// 日跨ぎ勤怠を評価し、明け休みが必要な場合は翌日のレコードを生成して返す。
    /// </summary>
    public OvernightRestDecision Evaluate(
        AttendanceRecord record,
        AttendanceRecord? nextDayExisting)
    {
        if (!record.IsOvernight || record.ClockIn == null || record.ClockOut == null)
            return OvernightRestDecision.NotApplicable();

        var policyResult = _policy.Evaluate(record.ClockIn.Value, record.ClockOut.Value, record.IsOvernight);
        var nextDay = record.Date.Date.AddDays(1);

        if (!policyResult.RequiresNextDayRest)
        {
            return new OvernightRestDecision(
                policyResult, nextDay, null,
                nextDayExisting?.Status == AttendanceStatus.Present);
        }

        // 翌日に出勤が登録済み → 矛盾
        if (nextDayExisting?.Status == AttendanceStatus.Present)
        {
            throw new InvalidOperationException(
                $"退勤{record.ClockOut.Value:HH:mm}は{_policy.MandatoryRestThreshold:HH:mm}以降のため、" +
                $"翌日{nextDay:yyyy/MM/dd}は明け休みが必要ですが、既に出勤が登録されています。");
        }

        // 翌日に既に明け休みがある → 重複登録不要
        if (nextDayExisting?.Status == AttendanceStatus.NightShiftRest)
        {
            return new OvernightRestDecision(policyResult, nextDay, null, false);
        }

        // 翌日未登録 → 明け休みレコードを生成
        var restRecord = AttendanceRecord.CreateAbsent(
            record.EmployeeId, nextDay, "夜勤明け休み（自動登録）", DateTime.UtcNow);
        restRecord.Update(null, null, 0, AttendanceStatus.NightShiftRest,
            "", "夜勤明け休み（自動登録）", DateTime.UtcNow);

        return new OvernightRestDecision(policyResult, nextDay, restRecord, false);
    }
}

/// <summary>
/// 明け休み判定結果。
/// </summary>
public record OvernightRestDecision(
    OvernightRestResult PolicyResult,
    DateTime NextDay,
    AttendanceRecord? RestRecord,
    bool HasConflict)
{
    /// <summary>明け休みレコードが生成されたか</summary>
    public bool AutoRegistered => RestRecord != null;

    public static OvernightRestDecision NotApplicable() =>
        new(OvernightRestResult.NotApplicable(), default, null, false);

    public bool IsApplicable => PolicyResult.Level != OvernightRestLevel.NotApplicable;
}

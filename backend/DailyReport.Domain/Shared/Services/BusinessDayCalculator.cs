namespace DailyReport.Domain.Shared.Services;

/// <summary>
/// 営業日計算サービス。土日・祝日を除外した営業日数を算出する。
///
/// 【計算ルール】
///   - 土曜日・日曜日は営業日ではない
///   - 祝日リストに含まれる日は営業日ではない
///   - 開始日と終了日はどちらも含む（閉区間）
/// </summary>
public static class BusinessDayCalculator
{
    /// <summary>
    /// 指定期間内の営業日数を計算する。
    /// </summary>
    public static int CountBusinessDays(DateTime from, DateTime to, IReadOnlySet<DateTime> holidays)
    {
        if (from > to) return 0;

        var count = 0;
        for (var date = from.Date; date <= to.Date; date = date.AddDays(1))
        {
            if (IsBusinessDay(date, holidays))
                count++;
        }
        return count;
    }

    /// <summary>
    /// 2つの期間の重なりを求め、その中の営業日数を計算する。
    /// 例：休暇期間(4/28〜5/2) と 対象月(5/1〜5/31) → 重なり(5/1〜5/2) → 営業日数
    /// </summary>
    public static int CountOverlappingBusinessDays(
        DateTime leaveStart, DateTime leaveEnd,
        DateTime periodStart, DateTime periodEnd,
        IReadOnlySet<DateTime> holidays)
    {
        var overlapStart = leaveStart.Date > periodStart.Date ? leaveStart.Date : periodStart.Date;
        var overlapEnd = leaveEnd.Date < periodEnd.Date ? leaveEnd.Date : periodEnd.Date;

        if (overlapStart > overlapEnd) return 0;

        return CountBusinessDays(overlapStart, overlapEnd, holidays);
    }

    public static bool IsBusinessDay(DateTime date, IReadOnlySet<DateTime> holidays)
    {
        if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
            return false;
        if (holidays.Contains(date.Date))
            return false;
        return true;
    }
}

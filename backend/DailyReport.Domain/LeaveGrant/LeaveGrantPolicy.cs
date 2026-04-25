namespace DailyReport.Domain.LeaveGrantAggregate;

/// <summary>
/// 年次有給休暇の法定付与ルール（労働基準法第39条）。
///
/// 【法定付与日数（週5日以上勤務の場合）】
///   勤続 6ヶ月  → 10日
///   勤続 1年6ヶ月 → 11日
///   勤続 2年6ヶ月 → 12日
///   勤続 3年6ヶ月 → 14日
///   勤続 4年6ヶ月 → 16日
///   勤続 5年6ヶ月 → 18日
///   勤続 6年6ヶ月以上 → 20日（上限）
///
/// 【付与タイミング】
///   - 入社日基準：入社6ヶ月後に初回付与、以降毎年入社応当日
///   - 一斉付与基準：会社が定める基準日（例：4/1）に全員一斉付与
///     ※一斉付与の場合、入社〜基準日の按分付与あり
/// </summary>
public static class LeaveGrantPolicy
{
    private static readonly (int ServiceMonths, decimal Days)[] GrantTable =
    [
        (6, 10),    // 6ヶ月
        (18, 11),   // 1年6ヶ月
        (30, 12),   // 2年6ヶ月
        (42, 14),   // 3年6ヶ月
        (54, 16),   // 4年6ヶ月
        (66, 18),   // 5年6ヶ月
        (78, 20),   // 6年6ヶ月以上（上限）
    ];

    /// <summary>
    /// 勤続月数に応じた法定付与日数を返す。
    /// まだ6ヶ月未満なら0日。
    /// </summary>
    public static decimal CalculateGrantDays(int serviceMonths)
    {
        if (serviceMonths < 6) return 0;

        decimal days = 0;
        foreach (var (months, grantDays) in GrantTable)
        {
            if (serviceMonths >= months)
                days = grantDays;
            else
                break;
        }
        return days;
    }

    /// <summary>
    /// 入社日基準：次回付与日を計算する。
    /// 入社6ヶ月後に初回、以降1年ごと。
    /// </summary>
    public static DateTime CalculateNextGrantDate(DateTime hireDate, DateTime asOf)
    {
        // 初回：入社6ヶ月後
        var firstGrant = hireDate.AddMonths(6);
        if (asOf < firstGrant)
            return firstGrant;

        // 2回目以降：初回付与日から1年ごと
        var years = 1;
        while (firstGrant.AddYears(years) <= asOf)
            years++;

        return firstGrant.AddYears(years);
    }

    /// <summary>
    /// 入社日基準：指定日時点で付与すべき全ての付与情報を生成する。
    /// 既存の付与と比較して未付与分のみ返す。
    /// </summary>
    public static IReadOnlyList<(DateTime GrantDate, decimal Days, int ServiceMonths)> CalculateAllGrants(
        DateTime hireDate, DateTime asOf)
    {
        var grants = new List<(DateTime, decimal, int)>();

        // 初回：入社6ヶ月後
        var grantDate = hireDate.AddMonths(6);
        if (grantDate > asOf) return grants;

        while (grantDate <= asOf)
        {
            var serviceMonths = CalculateServiceMonths(hireDate, grantDate);
            var days = CalculateGrantDays(serviceMonths);
            if (days > 0)
                grants.Add((grantDate, days, serviceMonths));

            // 次回は1年後
            grantDate = grantDate.AddYears(1);
        }

        return grants;
    }

    /// <summary>
    /// 一斉付与基準：基準日（例：4/1）に全員一斉付与する場合の付与情報を生成。
    /// 入社初年度は按分（入社日〜基準日の月数/12 × 付与日数、切り上げ）。
    /// </summary>
    public static IReadOnlyList<(DateTime GrantDate, decimal Days, int ServiceMonths)> CalculateUnifiedGrants(
        DateTime hireDate, DateTime asOf, int unifiedMonth, int unifiedDay)
    {
        var grants = new List<(DateTime, decimal, int)>();

        // 入社6ヶ月後の日付
        var eligibleDate = hireDate.AddMonths(6);

        // 最初の基準日を見つける
        var grantDate = new DateTime(hireDate.Year, unifiedMonth, unifiedDay);
        if (grantDate <= hireDate)
            grantDate = grantDate.AddYears(1);

        // 入社〜6ヶ月の間にある基準日は前倒し付与（按分）
        if (grantDate < eligibleDate && grantDate > hireDate)
        {
            // 前倒し按分付与
            var serviceMonths = CalculateServiceMonths(hireDate, grantDate);
            var fullDays = CalculateGrantDays(6); // 6ヶ月到達時の日数をベースに按分
            var ratio = (decimal)serviceMonths / 12m;
            var prorated = Math.Ceiling(fullDays * ratio);
            if (prorated > 0 && grantDate <= asOf)
                grants.Add((grantDate, prorated, serviceMonths));

            grantDate = grantDate.AddYears(1);
        }

        while (grantDate <= asOf)
        {
            var serviceMonths = CalculateServiceMonths(hireDate, grantDate);
            var days = CalculateGrantDays(serviceMonths);
            if (days > 0)
                grants.Add((grantDate, days, serviceMonths));

            grantDate = grantDate.AddYears(1);
        }

        return grants;
    }

    /// <summary>
    /// 入社日から指定日までの勤続月数を計算する。
    /// </summary>
    public static int CalculateServiceMonths(DateTime hireDate, DateTime asOf)
    {
        var months = (asOf.Year - hireDate.Year) * 12 + (asOf.Month - hireDate.Month);
        if (asOf.Day < hireDate.Day) months--;
        return Math.Max(0, months);
    }

    /// <summary>
    /// 5日取得義務の対象か判定（年10日以上付与された従業員が対象）。
    /// </summary>
    public static bool IsSubjectToFiveDayRule(decimal grantedDays) => grantedDays >= 10;

    /// <summary>
    /// 法定スケジュールのうち、既存の付与記録にない「未付与分」を抽出する。
    /// </summary>
    public static IReadOnlyList<(DateTime GrantDate, decimal Days, int ServiceMonths)> FindPendingGrants(
        DateTime hireDate, GrantBasis grantBasis, DateTime asOf,
        IReadOnlyList<LeaveGrant> existingGrants)
    {
        var expectedGrants = grantBasis == GrantBasis.EntryDate
            ? CalculateAllGrants(hireDate, asOf)
            : CalculateUnifiedGrants(hireDate, asOf, 4, 1);

        var existingDates = existingGrants.Select(g => g.GrantDate.Date).ToHashSet();

        return expectedGrants
            .Where(g => !existingDates.Contains(g.GrantDate.Date))
            .ToList();
    }

    /// <summary>
    /// 法定スケジュールのうち、指定月に該当する付与予定を検索する。
    /// </summary>
    public static (DateTime GrantDate, decimal Days, int ServiceMonths)? FindScheduledGrantInMonth(
        DateTime hireDate, GrantBasis grantBasis, int year, int month,
        IReadOnlyList<LeaveGrant> existingGrants)
    {
        var monthEnd = new DateTime(year, month, DateTime.DaysInMonth(year, month));
        var expectedGrants = grantBasis == GrantBasis.EntryDate
            ? CalculateAllGrants(hireDate, monthEnd)
            : CalculateUnifiedGrants(hireDate, monthEnd, 4, 1);

        var existingDates = existingGrants.Select(g => g.GrantDate.Date).ToHashSet();
        var monthStart = new DateTime(year, month, 1);

        return expectedGrants
            .Where(g => g.GrantDate.Date >= monthStart && g.GrantDate.Date <= monthEnd)
            .Select(g => ((DateTime, decimal, int)?)g)
            .FirstOrDefault();
    }
}

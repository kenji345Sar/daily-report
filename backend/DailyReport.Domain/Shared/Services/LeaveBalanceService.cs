using DailyReport.Domain.AnnualLeaveAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.LeaveGrantAggregate;

namespace DailyReport.Domain.Shared.Services;

/// <summary>
/// 有給残数計算ドメインサービス。FIFO消化・繰越・5日取得義務・時間休上限を管理。
///
/// 【残数計算ルール】
///   - 有効（未失効）な付与の残日数を合算
///   - 消化はFIFO：古い付与から先に消化
///   - 繰越は自動：前回付与の未消化分は有効期限（2年）まで利用可能
///
/// 【5日取得義務（労基法改正2019年）】
///   - 年10日以上付与された従業員が対象
///   - 付与日から1年以内に最低5日取得する義務
///
/// 【時間休上限】
///   - 年5日分まで
/// </summary>
public static class LeaveBalanceService
{
    public const decimal MaxHourlyLeaveDaysPerYear = 5m;

    /// <summary>
    /// 指定日時点の有給残日数を計算する。
    /// </summary>
    public static decimal CalculateRemainingDays(
        IReadOnlyList<LeaveGrant> activeGrants)
    {
        return activeGrants.Sum(g => g.RemainingDays);
    }

    /// <summary>
    /// 有給取得時にFIFO（古い付与から順に）消化する。
    /// 各Grantの消化量を返す。
    /// </summary>
    public static IReadOnlyList<(int GrantId, decimal ConsumedDays)> ConsumeByFifo(
        IReadOnlyList<LeaveGrant> activeGrants, decimal daysToConsume)
    {
        var result = new List<(int, decimal)>();
        var remaining = daysToConsume;

        foreach (var grant in activeGrants.OrderBy(g => g.GrantDate))
        {
            if (remaining <= 0) break;

            var consumed = grant.Consume(remaining);
            if (consumed > 0)
            {
                result.Add((grant.Id, consumed));
                remaining -= consumed;
            }
        }

        if (remaining > 0)
            throw new InvalidOperationException(
                $"有給残日数が不足しています。不足日数: {remaining}日");

        return result;
    }

    /// <summary>
    /// 時間休の年間上限をチェックし、超過する場合は例外をスローする。
    /// </summary>
    public static void EnsureHourlyLeaveWithinLimit(
        IReadOnlyList<AnnualLeave> leaves, LeaveGrant latestGrant,
        decimal newHourlyDays)
    {
        var grantEnd = latestGrant.GrantDate.AddYears(1).AddDays(-1);
        var hourlyUsed = CalculateHourlyLeaveUsedDays(leaves, latestGrant.GrantDate, grantEnd);

        if (hourlyUsed + newHourlyDays > MaxHourlyLeaveDaysPerYear)
            throw new InvalidOperationException(
                $"時間休の年間上限（{MaxHourlyLeaveDaysPerYear}日分）を超えます。" +
                $"使用済み: {hourlyUsed}日、申請: {newHourlyDays}日");
    }

    /// <summary>
    /// 有給申請の残数チェックとFIFO消化を一括で行う。
    /// 消化されたGrantのリストを返す。
    /// </summary>
    public static IReadOnlyList<LeaveGrant> ValidateAndConsume(
        IReadOnlyList<LeaveGrant> activeGrants, decimal days)
    {
        var remaining = CalculateRemainingDays(activeGrants);
        if (days > remaining)
            throw new InvalidOperationException(
                $"有給残日数が不足しています。残日数: {remaining}日、申請日数: {days}日");

        var consumed = ConsumeByFifo(activeGrants, days);
        return consumed.Select(c => activeGrants.First(g => g.Id == c.GrantId)).ToList();
    }

    /// <summary>
    /// 5日取得義務チェック。
    /// </summary>
    public static FiveDayObligationResult CheckFiveDayObligation(
        LeaveGrant latestGrant,
        IReadOnlyList<AnnualLeave> leaves,
        DateTime asOf)
    {
        if (!LeaveGrantPolicy.IsSubjectToFiveDayRule(latestGrant.GrantedDays))
        {
            return new FiveDayObligationResult(
                IsSubject: false, GrantedDays: latestGrant.GrantedDays,
                UsedDaysInPeriod: 0, RequiredDays: 0, RemainingToFulfill: 0,
                DeadlineDate: latestGrant.GrantDate.AddYears(1), IsFulfilled: true);
        }

        var periodStart = latestGrant.GrantDate;
        var periodEnd = latestGrant.GrantDate.AddYears(1).AddDays(-1);

        var usedInPeriod = leaves
            .Where(l => l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.Pending)
            .Where(l => l.StartDate.Date >= periodStart && l.StartDate.Date <= periodEnd)
            .Sum(l => l.Days);

        var requiredDays = 5m;

        return new FiveDayObligationResult(
            IsSubject: true, GrantedDays: latestGrant.GrantedDays,
            UsedDaysInPeriod: usedInPeriod, RequiredDays: requiredDays,
            RemainingToFulfill: Math.Max(0, requiredDays - usedInPeriod),
            DeadlineDate: periodEnd, IsFulfilled: usedInPeriod >= requiredDays);
    }

    /// <summary>
    /// 時間休の年間使用日数（日換算）を計算する。
    /// </summary>
    public static decimal CalculateHourlyLeaveUsedDays(
        IReadOnlyList<AnnualLeave> leaves, DateTime grantStart, DateTime grantEnd)
    {
        return leaves
            .Where(l => l.LeaveType == LeaveType.Hourly)
            .Where(l => l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.Pending)
            .Where(l => l.StartDate.Date >= grantStart && l.StartDate.Date <= grantEnd)
            .Sum(l => l.Days);
    }
}

public record FiveDayObligationResult(
    bool IsSubject, decimal GrantedDays,
    decimal UsedDaysInPeriod, decimal RequiredDays,
    decimal RemainingToFulfill, DateTime DeadlineDate,
    bool IsFulfilled);

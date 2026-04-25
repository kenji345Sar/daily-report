namespace DailyReport.Domain.LeaveGrantAggregate;

/// <summary>
/// 有給付与記録。付与ごとに1レコード。時効2年で失効。
///
/// 【業務ルール】
///   - 各付与には有効期限がある（付与日から2年）
///   - 消化はFIFO（古い付与から先に消化）
///   - 有効期限を過ぎた残日数は失効する
///   - 繰越 = 前回付与の未消化分が有効期限内であれば自動的に利用可能
/// </summary>
public class LeaveGrant
{
    public int Id { get; private set; }
    public int EmployeeId { get; private set; }

    /// <summary>付与日</summary>
    public DateTime GrantDate { get; private set; }

    /// <summary>失効日（付与日 + 2年）</summary>
    public DateTime ExpiryDate { get; private set; }

    /// <summary>付与日数</summary>
    public decimal GrantedDays { get; private set; }

    /// <summary>消化済み日数</summary>
    public decimal UsedDays { get; private set; }

    /// <summary>残日数</summary>
    public decimal RemainingDays => GrantedDays - UsedDays;

    /// <summary>付与時の勤続年数（月単位）</summary>
    public int ServiceMonths { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private LeaveGrant() { }

    public static LeaveGrant Create(int employeeId, DateTime grantDate, decimal grantedDays, int serviceMonths, DateTime now)
    {
        if (grantedDays <= 0)
            throw new ArgumentException("付与日数は0より大きい必要があります。");

        return new LeaveGrant
        {
            EmployeeId = employeeId,
            GrantDate = grantDate.Date,
            ExpiryDate = grantDate.Date.AddYears(2),
            GrantedDays = grantedDays,
            UsedDays = 0,
            ServiceMonths = serviceMonths,
            CreatedAt = now
        };
    }

    /// <summary>
    /// 指定日時点で有効（未失効）かどうか。
    /// </summary>
    public bool IsActiveOn(DateTime date) => date.Date < ExpiryDate.Date;

    /// <summary>
    /// この付与から消化可能な日数を返す。
    /// </summary>
    public decimal AvailableDays(DateTime asOf)
    {
        if (!IsActiveOn(asOf)) return 0;
        return RemainingDays;
    }

    /// <summary>
    /// この付与から指定日数を消化する。
    /// </summary>
    public decimal Consume(decimal days)
    {
        if (days <= 0) return 0;

        var consumable = Math.Min(days, RemainingDays);
        UsedDays += consumable;
        return consumable;
    }

    /// <summary>
    /// 消化を戻す（取消時）。
    /// </summary>
    public void Restore(decimal days)
    {
        if (days <= 0) return;
        UsedDays = Math.Max(0, UsedDays - days);
    }
}

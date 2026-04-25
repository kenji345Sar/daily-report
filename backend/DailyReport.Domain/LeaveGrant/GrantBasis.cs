namespace DailyReport.Domain.LeaveGrantAggregate;

/// <summary>
/// 有給付与基準。
/// </summary>
public enum GrantBasis
{
    /// <summary>入社日基準：入社日から6ヶ月後に初回付与、以降1年ごと</summary>
    EntryDate = 0,

    /// <summary>一斉付与基準：毎年基準日（例：4/1）に全員一斉付与</summary>
    Unified = 1
}

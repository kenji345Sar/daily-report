using DailyReport.Domain.Shared.Services;

namespace DailyReport.Domain.AnnualLeaveAggregate;

/// <summary>
/// 年次有給休暇申請。従業員が申請し、承認・却下・取消の状態遷移を持つ。
///
/// 【業務ルール】
///   - 開始日は終了日以前でなければならない
///   - 全日休は営業日（土日祝除外）ベースで日数計算
///   - 半休（午前/午後）は常に0.5日
///   - 時間休は時間数を指定し、所定労働時間で日数換算
///   - 時間休は年5日分（所定労働時間×5）が上限
///   - 承認済み・申請中の申請のみ取消可能
///   - 却下済み・取消済みの申請は状態変更不可
/// </summary>
public class AnnualLeave
{
    public int Id { get; private set; }
    public int EmployeeId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public LeaveType LeaveType { get; private set; }
    public LeaveStatus Status { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    /// <summary>消化日数（営業日ベース。時間休は日数換算後の値）</summary>
    public decimal Days { get; private set; }

    /// <summary>時間休の場合の時間数（時間休以外は null）</summary>
    public decimal? Hours { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }

    private AnnualLeave() { }

    /// <summary>全日休・半休の作成</summary>
    public static AnnualLeave Create(
        int employeeId, DateTime startDate, DateTime endDate,
        LeaveType leaveType, string reason, DateTime now,
        IReadOnlySet<DateTime> holidays)
    {
        if (leaveType == LeaveType.Hourly)
            throw new ArgumentException("時間休は CreateHourly を使用してください。");
        if (startDate > endDate)
            throw new ArgumentException("開始日は終了日以前である必要があります。");

        var days = CalculateDays(startDate, endDate, leaveType, holidays);
        if (days <= 0)
            throw new ArgumentException("指定期間に営業日が含まれていません。");

        return new AnnualLeave
        {
            EmployeeId = employeeId,
            StartDate = startDate,
            EndDate = endDate,
            LeaveType = leaveType,
            Status = LeaveStatus.Pending,
            Reason = reason,
            Days = days,
            Hours = null,
            CreatedAt = now
        };
    }

    /// <summary>時間休の作成</summary>
    public static AnnualLeave CreateHourly(
        int employeeId, DateTime date, decimal hours,
        decimal hoursPerDay, string reason, DateTime now,
        IReadOnlySet<DateTime> holidays)
    {
        if (hours <= 0)
            throw new ArgumentException("時間数は0より大きい必要があります。");
        if (hours > hoursPerDay)
            throw new ArgumentException($"1日の所定労働時間（{hoursPerDay}時間）を超えています。");
        if (!BusinessDayCalculator.IsBusinessDay(date.Date, holidays))
            throw new ArgumentException("指定日は営業日ではありません。");

        var days = Math.Round(hours / hoursPerDay, 2);

        return new AnnualLeave
        {
            EmployeeId = employeeId,
            StartDate = date.Date,
            EndDate = date.Date,
            LeaveType = LeaveType.Hourly,
            Status = LeaveStatus.Pending,
            Reason = reason,
            Days = days,
            Hours = hours,
            CreatedAt = now
        };
    }

    public void Approve(DateTime now)
    {
        if (Status != LeaveStatus.Pending)
            throw new InvalidOperationException($"申請中の休暇のみ承認できます。現在のステータス: {Status}");

        Status = LeaveStatus.Approved;
        ApprovedAt = now;
    }

    public void Reject()
    {
        if (Status != LeaveStatus.Pending)
            throw new InvalidOperationException($"申請中の休暇のみ却下できます。現在のステータス: {Status}");

        Status = LeaveStatus.Rejected;
    }

    public void Cancel()
    {
        if (Status != LeaveStatus.Pending && Status != LeaveStatus.Approved)
            throw new InvalidOperationException($"申請中または承認済みの休暇のみ取消できます。現在のステータス: {Status}");

        Status = LeaveStatus.Cancelled;
    }

    /// <summary>
    /// この休暇が指定期間内で消費する営業日数を計算する。
    /// 月跨ぎの按分に使用。
    /// </summary>
    public decimal CalculateDaysInPeriod(DateTime periodStart, DateTime periodEnd, IReadOnlySet<DateTime> holidays)
    {
        if (LeaveType == LeaveType.HalfDayAm || LeaveType == LeaveType.HalfDayPm)
        {
            if (StartDate.Date >= periodStart.Date && StartDate.Date <= periodEnd.Date)
                return 0.5m;
            return 0m;
        }

        if (LeaveType == LeaveType.Hourly)
        {
            if (StartDate.Date >= periodStart.Date && StartDate.Date <= periodEnd.Date)
                return Days;
            return 0m;
        }

        return BusinessDayCalculator.CountOverlappingBusinessDays(
            StartDate, EndDate, periodStart, periodEnd, holidays);
    }

    private static decimal CalculateDays(DateTime startDate, DateTime endDate, LeaveType leaveType, IReadOnlySet<DateTime> holidays)
    {
        if (leaveType == LeaveType.HalfDayAm || leaveType == LeaveType.HalfDayPm)
        {
            if (!BusinessDayCalculator.IsBusinessDay(startDate.Date, holidays))
                return 0m;
            return 0.5m;
        }

        return BusinessDayCalculator.CountBusinessDays(startDate, endDate, holidays);
    }
}

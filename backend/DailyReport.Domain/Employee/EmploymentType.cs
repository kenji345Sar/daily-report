namespace DailyReport.Domain.EmployeeAggregate;

/// <summary>
/// 雇用形態。
/// </summary>
public enum EmploymentType
{
    /// <summary>正社員</summary>
    FullTime = 0,

    /// <summary>契約社員</summary>
    Contract = 1,

    /// <summary>パート・アルバイト</summary>
    PartTime = 2
}

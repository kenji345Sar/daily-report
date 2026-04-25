using DailyReport.Domain.LeaveGrantAggregate;

namespace DailyReport.Domain.EmployeeAggregate;

/// <summary>
/// 従業員。日報・シフト・有給休暇の主体。
///
/// 【業務ルール】
///   - 従業員名・社員番号は必須
///   - 所属店舗（StoreId）は必須
///   - 付与基準（入社日基準 / 一斉付与基準）を保持
///   - 1日の所定労働時間を保持（時間休の日数換算に使用）
/// </summary>
public class Employee
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string EmployeeNumber { get; private set; } = string.Empty;
    public int StoreId { get; private set; }
    public string Position { get; private set; } = string.Empty;
    public EmploymentType EmploymentType { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public DateTime HireDate { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    /// <summary>付与基準</summary>
    public GrantBasis GrantBasis { get; private set; }

    /// <summary>1日の所定労働時間（時間休の換算用、デフォルト8時間）</summary>
    public decimal HoursPerDay { get; private set; }

    private Employee() { }

    public static Employee Create(
        string name, string employeeNumber, int storeId,
        string position, EmploymentType employmentType, string email,
        DateTime hireDate, GrantBasis grantBasis, decimal hoursPerDay, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("従業員名は必須です。");
        if (string.IsNullOrWhiteSpace(employeeNumber))
            throw new ArgumentException("社員番号は必須です。");
        if (storeId <= 0)
            throw new ArgumentException("所属店舗は必須です。");
        if (hoursPerDay <= 0)
            throw new ArgumentException("所定労働時間は0より大きい必要があります。");

        return new Employee
        {
            Name = name,
            EmployeeNumber = employeeNumber,
            StoreId = storeId,
            Position = position,
            EmploymentType = employmentType,
            Email = email,
            HireDate = hireDate,
            GrantBasis = grantBasis,
            HoursPerDay = hoursPerDay,
            IsActive = true,
            CreatedAt = now
        };
    }

    public void Update(string name, int storeId, string position,
        EmploymentType employmentType, string email, decimal hoursPerDay)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("従業員名は必須です。");

        Name = name;
        StoreId = storeId;
        Position = position;
        EmploymentType = employmentType;
        Email = email;
        HoursPerDay = hoursPerDay;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    public decimal ConvertHoursToDays(decimal hours)
    {
        return Math.Round(hours / HoursPerDay, 2);
    }
}

namespace DailyReport.Domain.StoreAggregate;

/// <summary>
/// 店舗/部署。従業員の所属先。
///
/// 【業務ルール】
///   - 店舗名は必須かつ一意
///   - 一斉付与基準の場合の基準月・基準日を保持
/// </summary>
public class Store
{
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Store() { }

    public static Store Create(string name, string code, string address, string phone, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("店舗名は必須です。");
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("店舗コードは必須です。");

        return new Store
        {
            Name = name,
            Code = code,
            Address = address,
            Phone = phone,
            IsActive = true,
            CreatedAt = now
        };
    }

    public void Update(string name, string code, string address, string phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("店舗名は必須です。");

        Name = name;
        Code = code;
        Address = address;
        Phone = phone;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

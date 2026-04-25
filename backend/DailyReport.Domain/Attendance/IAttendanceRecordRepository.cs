namespace DailyReport.Domain.AttendanceAggregate;

public interface IAttendanceRecordRepository
{
    Task<AttendanceRecord?> GetByIdAsync(int id);
    Task<AttendanceRecord?> GetByEmployeeDateAsync(int employeeId, DateTime date);
    Task<IReadOnlyList<AttendanceRecord>> GetByEmployeeMonthAsync(int employeeId, int year, int month);
    Task<IReadOnlyList<AttendanceRecord>> GetByStoreMonthAsync(int storeId, int year, int month);
    Task<int> AddAsync(AttendanceRecord record);
    Task UpdateAsync(AttendanceRecord record);
}

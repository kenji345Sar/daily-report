using DailyReport.Application.Dtos;
using DailyReport.Domain.AttendanceAggregate;
using DailyReport.Domain.EmployeeAggregate;
using DailyReport.Domain.Shared.Services;
using DailyReport.Domain.ShiftAggregate;
using DailyReport.Domain.ShiftPatternAggregate;

namespace DailyReport.Application.UseCases.Attendances;

public class CreateAttendanceUseCase(
    IAttendanceRecordRepository attendanceRepo,
    IShiftAssignmentRepository shiftRepo,
    IShiftPatternRepository patternRepo,
    IEmployeeRepository employeeRepo,
    IUnitOfWork unitOfWork)
{
    private static readonly OvernightRestService RestService = new();

    public async Task<CreateAttendanceResultDto> ExecuteAsync(CreateAttendanceRequestDto dto)
    {
        return await unitOfWork.ExecuteAsync(async () =>
        {
            _ = await employeeRepo.GetByIdAsync(dto.EmployeeId)
                ?? throw new KeyNotFoundException($"従業員ID {dto.EmployeeId} が見つかりません。");

            var existing = await attendanceRepo.GetByEmployeeDateAsync(dto.EmployeeId, dto.Date);
            if (existing != null)
                throw new InvalidOperationException($"{dto.Date:yyyy/MM/dd}の勤怠は既に登録済みです。");

            var status = (AttendanceStatus)dto.Status;
            AttendanceRecord record;

            if (status == AttendanceStatus.Absent || status == AttendanceStatus.PaidLeave || status == AttendanceStatus.NightShiftRest)
            {
                record = AttendanceRecord.CreateAbsent(dto.EmployeeId, dto.Date, dto.Note, DateTime.UtcNow);
                if (status != AttendanceStatus.Absent)
                    record.Update(null, null, 0, status, "", dto.Note, DateTime.UtcNow);
            }
            else
            {
                var clockIn = TimeOnly.Parse(dto.ClockIn!);
                var clockOut = TimeOnly.Parse(dto.ClockOut!);
                record = AttendanceRecord.CreatePresent(
                    dto.EmployeeId, dto.Date, clockIn, clockOut,
                    dto.BreakMinutes, dto.WorkDescription, dto.Note, DateTime.UtcNow);
            }

            // シフトとの差異計算（ドメインメソッド）
            var shift = await shiftRepo.GetByEmployeeDateAsync(dto.EmployeeId, dto.Date);
            if (shift?.ShiftPatternId != null)
            {
                var pattern = await patternRepo.GetByIdAsync(shift.ShiftPatternId.Value);
                if (pattern != null)
                    record.CalculateDifference(pattern.StartTime, pattern.EndTime);
            }

            var id = await attendanceRepo.AddAsync(record);

            // 明け休み判定（ドメインサービス）
            OvernightRestInfoDto? restInfo = null;
            var decision = RestService.Evaluate(
                record,
                record.IsOvernight ? await attendanceRepo.GetByEmployeeDateAsync(dto.EmployeeId, dto.Date.AddDays(1)) : null);

            if (decision.IsApplicable)
            {
                if (decision.AutoRegistered)
                    await attendanceRepo.AddAsync(decision.RestRecord!);

                restInfo = new OvernightRestInfoDto(
                    (int)decision.PolicyResult.Level,
                    decision.PolicyResult.Level switch
                    {
                        OvernightRestLevel.Ok => "翌日勤務可",
                        OvernightRestLevel.Warning => "翌日休み推奨",
                        OvernightRestLevel.MandatoryRest => "翌日明け休み必須",
                        _ => ""
                    },
                    decision.PolicyResult.Message,
                    decision.PolicyResult.RequiresNextDayRest,
                    decision.PolicyResult.IsWarning,
                    decision.NextDay,
                    decision.AutoRegistered
                );
            }

            return new CreateAttendanceResultDto(id, restInfo);
        });
    }
}

public class UpdateAttendanceUseCase(
    IAttendanceRecordRepository attendanceRepo,
    IShiftAssignmentRepository shiftRepo,
    IShiftPatternRepository patternRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(int id, UpdateAttendanceRequestDto dto)
    {
        await unitOfWork.ExecuteAsync(async () =>
        {
            var record = await attendanceRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"勤怠ID {id} が見つかりません。");

            var clockIn = dto.ClockIn != null ? TimeOnly.Parse(dto.ClockIn) : (TimeOnly?)null;
            var clockOut = dto.ClockOut != null ? TimeOnly.Parse(dto.ClockOut) : (TimeOnly?)null;

            record.Update(clockIn, clockOut, dto.BreakMinutes,
                (AttendanceStatus)dto.Status, dto.WorkDescription, dto.Note, DateTime.UtcNow);

            var shift = await shiftRepo.GetByEmployeeDateAsync(record.EmployeeId, record.Date);
            if (shift?.ShiftPatternId != null)
            {
                var pattern = await patternRepo.GetByIdAsync(shift.ShiftPatternId.Value);
                if (pattern != null)
                    record.CalculateDifference(pattern.StartTime, pattern.EndTime);
            }

            await attendanceRepo.UpdateAsync(record);
        });
    }
}

public class GetAttendancesUseCase(
    IAttendanceRecordRepository attendanceRepo,
    IEmployeeRepository employeeRepo)
{
    public async Task<IReadOnlyList<AttendanceRecordDto>> ExecuteAsync(int employeeId, int year, int month)
    {
        var employee = await employeeRepo.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        var records = await attendanceRepo.GetByEmployeeMonthAsync(employeeId, year, month);

        return records.Select(r => new AttendanceRecordDto(
            r.Id, r.EmployeeId, employee.Name,
            r.Date, (int)r.Status, GetStatusName(r.Status),
            r.ClockIn?.ToString("HH:mm"), r.ClockOut?.ToString("HH:mm"), r.IsOvernight,
            r.BreakMinutes, r.ActualWorkingHours,
            r.LateMinutes, r.EarlyLeaveMinutes, r.OvertimeMinutes,
            r.WorkDescription, r.Note, r.CreatedAt, r.UpdatedAt
        )).ToList();
    }

    internal static string GetStatusName(AttendanceStatus s) => s switch
    {
        AttendanceStatus.Present => "出勤",
        AttendanceStatus.Absent => "欠勤",
        AttendanceStatus.PaidLeave => "有給休暇",
        AttendanceStatus.Late => "遅刻",
        AttendanceStatus.EarlyLeave => "早退",
        AttendanceStatus.NightShiftRest => "明け",
        _ => "不明"
    };
}

public class GetMonthlyAttendanceSummaryUseCase(
    IAttendanceRecordRepository attendanceRepo,
    IShiftAssignmentRepository shiftRepo,
    IShiftPatternRepository patternRepo,
    IEmployeeRepository employeeRepo)
{
    public async Task<MonthlyAttendanceSummaryDto> ExecuteAsync(int employeeId, int year, int month)
    {
        var employee = await employeeRepo.GetByIdAsync(employeeId)
            ?? throw new KeyNotFoundException($"従業員ID {employeeId} が見つかりません。");

        var records = await attendanceRepo.GetByEmployeeMonthAsync(employeeId, year, month);
        var shifts = await shiftRepo.GetByEmployeeMonthAsync(employeeId, year, month);
        var patterns = await patternRepo.GetAllAsync();
        var patternMap = patterns.ToDictionary(p => p.Id);

        var workingDays = shifts.Count(s => s.ShiftPatternId != null);
        var scheduledHours = shifts
            .Where(s => s.ShiftPatternId != null && patternMap.ContainsKey(s.ShiftPatternId.Value))
            .Sum(s => patternMap[s.ShiftPatternId!.Value].WorkingHours);

        return new MonthlyAttendanceSummaryDto(
            employee.Id, employee.Name, year, month, workingDays,
            records.Count(r => r.Status == AttendanceStatus.Present),
            records.Count(r => r.Status == AttendanceStatus.Absent),
            records.Count(r => r.Status == AttendanceStatus.PaidLeave),
            records.Count(r => r.Status == AttendanceStatus.NightShiftRest),
            records.Sum(r => r.ActualWorkingHours), scheduledHours,
            records.Sum(r => r.LateMinutes), records.Sum(r => r.EarlyLeaveMinutes),
            records.Sum(r => r.OvertimeMinutes),
            records.Count(r => r.LateMinutes > 0), records.Count(r => r.EarlyLeaveMinutes > 0),
            records.Count(r => r.OvertimeMinutes > 0)
        );
    }
}

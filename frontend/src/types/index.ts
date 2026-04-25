export interface Store {
  id: number; name: string; code: string; address: string; phone: string; isActive: boolean; createdAt: string;
}
export interface Employee {
  id: number; name: string; employeeNumber: string; storeId: number; storeName: string;
  position: string; employmentType: number; employmentTypeName: string;
  email: string; hireDate: string; isActive: boolean;
  grantBasis: number; grantBasisName: string; hoursPerDay: number; createdAt: string;
}
export interface ShiftPattern {
  id: number; name: string; code: string; startTime: string; endTime: string;
  breakMinutes: number; workingHours: number; color: string; isActive: boolean; createdAt: string;
}
export interface ShiftDayCell {
  date: string; shiftPatternId: number | null; shiftPatternCode: string;
  startTime: string | null; endTime: string | null; note: string;
}
export interface ShiftEmployeeRow { employeeId: number; employeeName: string; days: ShiftDayCell[]; }
export interface MonthlyShiftTable { storeId: number; storeName: string; year: number; month: number; rows: ShiftEmployeeRow[]; }
export interface AttendanceRecord {
  id: number; employeeId: number; employeeName: string; date: string;
  status: number; statusName: string; clockIn: string | null; clockOut: string | null;
  breakMinutes: number; actualWorkingHours: number;
  lateMinutes: number; earlyLeaveMinutes: number; overtimeMinutes: number;
  workDescription: string; note: string; createdAt: string; updatedAt: string;
}
export interface MonthlyAttendanceSummary {
  employeeId: number; employeeName: string; year: number; month: number;
  workingDays: number; presentDays: number; absentDays: number; paidLeaveDays: number; nightShiftRestDays: number;
  totalWorkingHours: number; scheduledWorkingHours: number;
  totalLateMinutes: number; totalEarlyLeaveMinutes: number; totalOvertimeMinutes: number;
  lateDayCount: number; earlyLeaveDayCount: number; overtimeDayCount: number;
}
export interface Holiday { id: number; date: string; name: string; }
export interface LeaveBalance {
  employeeId: number; employeeName: string; totalGrantedDays: number; totalUsedDays: number;
  remainingDays: number; hourlyLeaveUsedDays: number; hourlyLeaveRemainingDays: number;
  fiveDayObligation: { isSubject: boolean; usedDaysInPeriod: number; requiredDays: number; remainingToFulfill: number; deadlineDate: string; isFulfilled: boolean; message: string; };
}

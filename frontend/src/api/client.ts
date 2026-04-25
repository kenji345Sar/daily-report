const BASE = import.meta.env.VITE_API_BASE || 'http://localhost:5142/api';

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${BASE}${path}`, {
    headers: { 'Content-Type': 'application/json' },
    ...init,
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({ message: res.statusText }));
    throw new Error(err.message || res.statusText);
  }
  if (res.status === 204) return undefined as T;
  return res.json();
}

const get = <T>(path: string) => request<T>(path);
const post = <T>(path: string, body: unknown) => request<T>(path, { method: 'POST', body: JSON.stringify(body) });
const put = (path: string, body: unknown) => request<void>(path, { method: 'PUT', body: JSON.stringify(body) });
const del = (path: string) => request<void>(path, { method: 'DELETE' });

import type { Store, Employee, ShiftPattern, MonthlyShiftTable, AttendanceRecord, MonthlyAttendanceSummary, Holiday, LeaveBalance } from '../types';

export const api = {
  // Stores
  getStores: () => get<Store[]>('/stores'),
  createStore: (d: { name: string; code: string; address: string; phone: string }) => post<Store>('/stores', d),

  // Employees
  getEmployees: (storeId?: number) => get<Employee[]>(`/employees${storeId ? `?storeId=${storeId}` : ''}`),
  createEmployee: (d: unknown) => post<Employee>('/employees', d),

  // Shift Patterns
  getShiftPatterns: () => get<ShiftPattern[]>('/shift-patterns'),
  createShiftPattern: (d: unknown) => post<ShiftPattern>('/shift-patterns', d),

  // Shifts
  getMonthlyShift: (storeId: number, year: number, month: number) =>
    get<MonthlyShiftTable>(`/shifts/monthly?storeId=${storeId}&year=${year}&month=${month}`),
  upsertShift: (d: { employeeId: number; date: string; shiftPatternId: number | null; note: string }) =>
    post<void>('/shifts', d),
  bulkUpsertShift: (shifts: { employeeId: number; date: string; shiftPatternId: number | null; note: string }[]) =>
    post<void>('/shifts/bulk', { shifts }),

  // Attendances
  getAttendances: (employeeId: number, year: number, month: number) =>
    get<AttendanceRecord[]>(`/attendances?employeeId=${employeeId}&year=${year}&month=${month}`),
  getAttendanceSummary: (employeeId: number, year: number, month: number) =>
    get<MonthlyAttendanceSummary>(`/attendances/summary?employeeId=${employeeId}&year=${year}&month=${month}`),
  createAttendance: (d: unknown) => post<{ id: number; overnightRest: { levelName: string; message: string; nextDayRestAutoRegistered: boolean } | null }>('/attendances', d),
  updateAttendance: (id: number, d: unknown) => put(`/attendances/${id}`, d),

  // Holidays
  getHolidays: (year: number) => get<Holiday[]>(`/holidays?year=${year}`),
  createHoliday: (d: { date: string; name: string }) => post<Holiday>('/holidays', d),
  deleteHoliday: (id: number) => del(`/holidays/${id}`),

  // Leave Balance
  getLeaveBalance: (employeeId: number) => get<LeaveBalance>(`/leave-balance?employeeId=${employeeId}`),
};

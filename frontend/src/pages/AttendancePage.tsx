import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Employee, AttendanceRecord, MonthlyAttendanceSummary } from '../types';

const now = new Date();

export default function AttendancePage() {
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [empId, setEmpId] = useState(0);
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [records, setRecords] = useState<AttendanceRecord[]>([]);
  const [summary, setSummary] = useState<MonthlyAttendanceSummary | null>(null);
  const [form, setForm] = useState({ date: '', clockIn: '09:00', clockOut: '18:00', breakMinutes: 60, status: 0, workDescription: '', note: '' });
  const [error, setError] = useState('');
  const [overnightInfo, setOvernightInfo] = useState<{ levelName: string; message: string; nextDayRestAutoRegistered: boolean } | null>(null);

  useEffect(() => { api.getEmployees().then(e => { setEmployees(e); if (e.length && !empId) setEmpId(e[0].id); }); }, []);
  useEffect(() => { if (empId) load(); }, [empId, year, month]);

  const load = () => {
    api.getAttendances(empId, year, month).then(setRecords);
    api.getAttendanceSummary(empId, year, month).then(setSummary);
  };

  const submit = async () => {
    try {
      setError(''); setOvernightInfo(null);
      const result = await api.createAttendance({ employeeId: empId, ...form });
      if (result.overnightRest) {
        setOvernightInfo({ levelName: result.overnightRest.levelName, message: result.overnightRest.message, nextDayRestAutoRegistered: result.overnightRest.nextDayRestAutoRegistered });
      }
      setForm({ ...form, date: '', workDescription: '', note: '' }); load();
    } catch (e: any) { setError(e.message); }
  };

  return (
    <div>
      <h2 className="section-title">勤怠 / 日報</h2>
      <div className="form-row">
        <div className="form-group"><label>従業員</label>
          <select value={empId} onChange={e => setEmpId(+e.target.value)}>
            {employees.map(e => <option key={e.id} value={e.id}>{e.name}</option>)}
          </select>
        </div>
        <div className="form-group"><label>年月</label>
          <input type="month" value={`${year}-${String(month).padStart(2, '0')}`} onChange={e => { const [y, m] = e.target.value.split('-'); setYear(+y); setMonth(+m); }} />
        </div>
      </div>

      {summary && (
        <div className="card">
          <div className="stat-grid">
            <div className="stat-item"><div className="stat-value">{summary.presentDays}</div><div className="stat-label">出勤日</div></div>
            <div className="stat-item"><div className="stat-value">{summary.totalWorkingHours}h</div><div className="stat-label">実働時間</div></div>
            <div className="stat-item"><div className="stat-value" style={{ color: summary.totalLateMinutes > 0 ? '#f44336' : undefined }}>{summary.totalLateMinutes}</div><div className="stat-label">遅刻(分)</div></div>
            <div className="stat-item"><div className="stat-value">{summary.totalOvertimeMinutes}</div><div className="stat-label">残業(分)</div></div>
            <div className="stat-item"><div className="stat-value">{summary.paidLeaveDays}</div><div className="stat-label">有給取得</div></div>
            <div className="stat-item"><div className="stat-value" style={{ color: '#ff9800' }}>{summary.nightShiftRestDays}</div><div className="stat-label">明け</div></div>
            <div className="stat-item"><div className="stat-value">{summary.absentDays}</div><div className="stat-label">欠勤</div></div>
          </div>
        </div>
      )}

      <div className="card">
        <strong>日報登録</strong>
        <div className="form-row" style={{ marginTop: 8 }}>
          <div className="form-group"><label>日付</label><input type="date" value={form.date} onChange={e => setForm({ ...form, date: e.target.value })} /></div>
          <div className="form-group"><label>ステータス</label>
            <select value={form.status} onChange={e => setForm({ ...form, status: +e.target.value })}>
              <option value={0}>出勤</option><option value={1}>欠勤</option><option value={2}>有給休暇</option><option value={5}>明け</option>
            </select>
          </div>
          {form.status === 0 && <>
            <div className="form-group"><label>出勤</label><input type="time" value={form.clockIn} onChange={e => setForm({ ...form, clockIn: e.target.value })} /></div>
            <div className="form-group"><label>退勤</label><input type="time" value={form.clockOut} onChange={e => setForm({ ...form, clockOut: e.target.value })} /></div>
            <div className="form-group"><label>休憩(分)</label><input type="number" value={form.breakMinutes} onChange={e => setForm({ ...form, breakMinutes: +e.target.value })} style={{ width: 60 }} /></div>
          </>}
          <div className="form-group"><label>業務内容</label><input value={form.workDescription} onChange={e => setForm({ ...form, workDescription: e.target.value })} style={{ width: 200 }} /></div>
          <button className="btn btn-primary" onClick={submit}>登録</button>
        </div>
        {error && <p className="error">{error}</p>}
        {overnightInfo && (
          <div style={{ marginTop: 8, padding: 10, borderRadius: 6, background: overnightInfo.nextDayRestAutoRegistered ? '#fff3e0' : '#e8f5e9', border: `1px solid ${overnightInfo.nextDayRestAutoRegistered ? '#ff9800' : '#4caf50'}` }}>
            <strong>{overnightInfo.levelName}</strong>: {overnightInfo.message}
            {overnightInfo.nextDayRestAutoRegistered && <div style={{ marginTop: 4, fontSize: 12, color: '#e65100' }}>翌日の「明け」が自動登録されました。</div>}
          </div>
        )}
      </div>

      <table>
        <thead><tr><th>日付</th><th>ステータス</th><th>出勤</th><th>退勤</th><th>実働</th><th>遅刻</th><th>早退</th><th>残業</th><th>業務内容</th></tr></thead>
        <tbody>
          {records.map(r => (
            <tr key={r.id}>
              <td>{r.date.slice(0, 10)}</td>
              <td><span className={`badge ${r.status === 0 ? 'badge-green' : r.status === 2 ? 'badge-blue' : r.status === 5 ? 'badge-yellow' : 'badge-red'}`}>{r.statusName}</span></td>
              <td>{r.clockIn || '-'}</td><td>{r.clockOut || '-'}</td>
              <td>{r.actualWorkingHours}h</td>
              <td style={{ color: r.lateMinutes > 0 ? '#f44336' : undefined }}>{r.lateMinutes > 0 ? `${r.lateMinutes}分` : '-'}</td>
              <td style={{ color: r.earlyLeaveMinutes > 0 ? '#ff9800' : undefined }}>{r.earlyLeaveMinutes > 0 ? `${r.earlyLeaveMinutes}分` : '-'}</td>
              <td style={{ color: r.overtimeMinutes > 0 ? '#2196F3' : undefined }}>{r.overtimeMinutes > 0 ? `${r.overtimeMinutes}分` : '-'}</td>
              <td>{r.workDescription}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

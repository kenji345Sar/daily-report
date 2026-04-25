import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Store, ShiftPattern, MonthlyShiftTable } from '../types';

const now = new Date();

export default function ShiftCalendarPage() {
  const [stores, setStores] = useState<Store[]>([]);
  const [patterns, setPatterns] = useState<ShiftPattern[]>([]);
  const [storeId, setStoreId] = useState(0);
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);
  const [table, setTable] = useState<MonthlyShiftTable | null>(null);
  const [editEmpId, setEditEmpId] = useState<number | null>(null);
  const [editDate, setEditDate] = useState('');
  const [editPatternId, setEditPatternId] = useState<number | null>(null);
  const [error, setError] = useState('');

  useEffect(() => { api.getStores().then(s => { setStores(s); if (s.length && !storeId) setStoreId(s[0].id); }); api.getShiftPatterns().then(setPatterns); }, []);
  useEffect(() => { if (storeId) loadTable(); }, [storeId, year, month]);

  const loadTable = () => api.getMonthlyShift(storeId, year, month).then(setTable).catch(e => setError(e.message));

  const patternMap = Object.fromEntries(patterns.map(p => [p.id, p]));

  // 月の日付一覧を自前で生成
  const daysInMonth = new Date(year, month, 0).getDate();
  const dates = Array.from({ length: daysInMonth }, (_, i) => {
    const d = new Date(year, month - 1, i + 1);
    return { date: d, day: i + 1, dow: d.getDay() };
  });

  const handleCellClick = (empId: number, date: string, currentPatternId: number | null) => {
    setEditEmpId(empId); setEditDate(date); setEditPatternId(currentPatternId);
  };

  const saveShift = async () => {
    if (editEmpId === null) return;
    try { await api.upsertShift({ employeeId: editEmpId, date: editDate, shiftPatternId: editPatternId, note: '' }); setEditEmpId(null); loadTable(); }
    catch (e: any) { setError(e.message); }
  };

  const dowLabel = ['日', '月', '火', '水', '木', '金', '土'];

  return (
    <div>
      <h2 className="section-title">シフト表</h2>
      <div className="form-row">
        <div className="form-group"><label>店舗</label>
          <select value={storeId} onChange={e => setStoreId(+e.target.value)}>
            {stores.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        </div>
        <div className="form-group"><label>年月</label>
          <input type="month" value={`${year}-${String(month).padStart(2, '0')}`} onChange={e => { const [y, m] = e.target.value.split('-'); setYear(+y); setMonth(+m); }} />
        </div>
      </div>
      {error && <p className="error">{error}</p>}

      {editEmpId !== null && (
        <div className="card">
          <strong>{table?.rows.find(r => r.employeeId === editEmpId)?.employeeName}</strong> - {editDate}
          <div className="form-row" style={{ marginTop: 8 }}>
            <select value={editPatternId ?? ''} onChange={e => setEditPatternId(e.target.value ? +e.target.value : null)}>
              <option value="">休み</option>
              {patterns.filter(p => p.isActive).map(p => <option key={p.id} value={p.id}>{p.name} ({p.startTime}-{p.endTime})</option>)}
            </select>
            <button className="btn btn-primary btn-sm" onClick={saveShift}>保存</button>
            <button className="btn btn-sm" onClick={() => setEditEmpId(null)}>キャンセル</button>
          </div>
        </div>
      )}

      {table && (
        <div style={{ overflowX: 'auto' }}>
          <table className="shift-table">
            <thead>
              <tr>
                <th className="emp-name">従業員</th>
                {dates.map(d => (
                  <th key={d.day} className={`day-header ${d.dow === 0 ? 'sun' : d.dow === 6 ? 'sat' : ''}`}>
                    <div>{d.day}</div>
                    <div style={{ fontSize: 9, fontWeight: 400 }}>{dowLabel[d.dow]}</div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {table.rows.length === 0 ? (
                <tr><td colSpan={daysInMonth + 1} style={{ textAlign: 'center', color: '#999', padding: 24 }}>この店舗に従業員が配属されていません</td></tr>
              ) : (
                table.rows.map(row => {
                  const dayMap = Object.fromEntries(row.days.map(d => [d.date.slice(0, 10), d]));
                  return (
                    <tr key={row.employeeId}>
                      <td className="emp-name">{row.employeeName}</td>
                      {dates.map(d => {
                        const dateStr = `${year}-${String(month).padStart(2, '0')}-${String(d.day).padStart(2, '0')}`;
                        const cell = dayMap[dateStr];
                        const p = cell?.shiftPatternId ? patternMap[cell.shiftPatternId] : null;
                        return (
                          <td key={d.day}
                            className="shift-cell"
                            style={{ background: p ? p.color + '22' : undefined, color: p ? p.color : '#ccc' }}
                            onClick={() => handleCellClick(row.employeeId, dateStr, cell?.shiftPatternId ?? null)}
                          >
                            {cell?.shiftPatternCode || '-'}
                          </td>
                        );
                      })}
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

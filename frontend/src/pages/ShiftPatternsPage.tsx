import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { ShiftPattern } from '../types';

export default function ShiftPatternsPage() {
  const [patterns, setPatterns] = useState<ShiftPattern[]>([]);
  const [form, setForm] = useState({ name: '', code: '', startTime: '09:00', endTime: '18:00', breakMinutes: 60, color: '#2196F3' });
  const [error, setError] = useState('');

  const load = () => api.getShiftPatterns().then(setPatterns);
  useEffect(() => { load(); }, []);

  const submit = async () => {
    try { await api.createShiftPattern(form); setForm({ ...form, name: '', code: '' }); load(); }
    catch (e: any) { setError(e.message); }
  };

  return (
    <div>
      <h2 className="section-title">シフトパターン</h2>
      <div className="form-row">
        <div className="form-group"><label>パターン名</label><input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></div>
        <div className="form-group"><label>コード</label><input value={form.code} onChange={e => setForm({ ...form, code: e.target.value })} /></div>
        <div className="form-group"><label>開始</label><input type="time" value={form.startTime} onChange={e => setForm({ ...form, startTime: e.target.value })} /></div>
        <div className="form-group"><label>終了</label><input type="time" value={form.endTime} onChange={e => setForm({ ...form, endTime: e.target.value })} /></div>
        <div className="form-group"><label>休憩(分)</label><input type="number" value={form.breakMinutes} onChange={e => setForm({ ...form, breakMinutes: +e.target.value })} style={{ width: 60 }} /></div>
        <div className="form-group"><label>色</label><input type="color" value={form.color} onChange={e => setForm({ ...form, color: e.target.value })} /></div>
        <button className="btn btn-primary" onClick={submit}>追加</button>
      </div>
      {error && <p className="error">{error}</p>}
      <table>
        <thead><tr><th>コード</th><th>パターン名</th><th>開始</th><th>終了</th><th>休憩</th><th>実働</th><th>色</th><th>状態</th></tr></thead>
        <tbody>
          {patterns.map(p => (
            <tr key={p.id}>
              <td>{p.code}</td><td>{p.name}</td><td>{p.startTime}</td><td>{p.endTime}</td>
              <td>{p.breakMinutes}分</td><td>{p.workingHours}h</td>
              <td><span style={{ background: p.color, color: '#fff', padding: '2px 10px', borderRadius: 4 }}>{p.color}</span></td>
              <td><span className={`badge ${p.isActive ? 'badge-green' : 'badge-gray'}`}>{p.isActive ? '有効' : '無効'}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

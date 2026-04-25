import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Employee, Store } from '../types';

export default function EmployeesPage() {
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [stores, setStores] = useState<Store[]>([]);
  const [form, setForm] = useState({ name: '', employeeNumber: '', storeId: 0, position: '', employmentType: 0, email: '', hireDate: '', grantBasis: 0, hoursPerDay: 8 });
  const [error, setError] = useState('');

  const load = () => { api.getEmployees().then(setEmployees); api.getStores().then(setStores); };
  useEffect(() => { load(); }, []);

  const submit = async () => {
    try { await api.createEmployee(form); setForm({ ...form, name: '', employeeNumber: '', position: '', email: '' }); load(); }
    catch (e: any) { setError(e.message); }
  };

  return (
    <div>
      <h2 className="section-title">従業員マスタ</h2>
      <div className="form-row">
        <div className="form-group"><label>氏名</label><input value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></div>
        <div className="form-group"><label>社員番号</label><input value={form.employeeNumber} onChange={e => setForm({ ...form, employeeNumber: e.target.value })} /></div>
        <div className="form-group"><label>店舗</label>
          <select value={form.storeId} onChange={e => setForm({ ...form, storeId: +e.target.value })}>
            <option value={0}>選択</option>
            {stores.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}
          </select>
        </div>
        <div className="form-group"><label>役職</label><input value={form.position} onChange={e => setForm({ ...form, position: e.target.value })} /></div>
        <div className="form-group"><label>雇用形態</label>
          <select value={form.employmentType} onChange={e => setForm({ ...form, employmentType: +e.target.value })}>
            <option value={0}>正社員</option><option value={1}>契約社員</option><option value={2}>パート</option>
          </select>
        </div>
        <div className="form-group"><label>メール</label><input value={form.email} onChange={e => setForm({ ...form, email: e.target.value })} /></div>
        <div className="form-group"><label>入社日</label><input type="date" value={form.hireDate} onChange={e => setForm({ ...form, hireDate: e.target.value })} /></div>
        <button className="btn btn-primary" onClick={submit}>追加</button>
      </div>
      {error && <p className="error">{error}</p>}
      <table>
        <thead><tr><th>社員番号</th><th>氏名</th><th>店舗</th><th>役職</th><th>雇用形態</th><th>メール</th><th>入社日</th><th>状態</th></tr></thead>
        <tbody>
          {employees.map(e => (
            <tr key={e.id}>
              <td>{e.employeeNumber}</td><td>{e.name}</td><td>{e.storeName}</td><td>{e.position}</td>
              <td>{e.employmentTypeName}</td><td>{e.email}</td><td>{e.hireDate.slice(0, 10)}</td>
              <td><span className={`badge ${e.isActive ? 'badge-green' : 'badge-gray'}`}>{e.isActive ? '有効' : '無効'}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

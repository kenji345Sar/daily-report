import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Employee, LeaveBalance } from '../types';

export default function LeavePage() {
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [empId, setEmpId] = useState(0);
  const [balance, setBalance] = useState<LeaveBalance | null>(null);
  const [error, setError] = useState('');

  useEffect(() => { api.getEmployees().then(e => { setEmployees(e); if (e.length && !empId) setEmpId(e[0].id); }); }, []);
  useEffect(() => { if (empId) api.getLeaveBalance(empId).then(setBalance).catch(e => setError(e.message)); }, [empId]);

  return (
    <div>
      <h2 className="section-title">有給休暇</h2>
      <div className="form-row">
        <div className="form-group"><label>従業員</label>
          <select value={empId} onChange={e => setEmpId(+e.target.value)}>
            {employees.map(e => <option key={e.id} value={e.id}>{e.name}</option>)}
          </select>
        </div>
      </div>
      {error && <p className="error">{error}</p>}

      {balance && (
        <>
          <div className="card">
            <div className="stat-grid">
              <div className="stat-item"><div className="stat-value" style={{ color: '#2e7d32' }}>{balance.remainingDays}</div><div className="stat-label">残日数</div></div>
              <div className="stat-item"><div className="stat-value">{balance.totalGrantedDays}</div><div className="stat-label">付与合計</div></div>
              <div className="stat-item"><div className="stat-value">{balance.totalUsedDays}</div><div className="stat-label">使用済み</div></div>
              <div className="stat-item"><div className="stat-value">{balance.hourlyLeaveRemainingDays}</div><div className="stat-label">時間休残(日換算)</div></div>
            </div>
          </div>

          <div className="card">
            <strong>5日取得義務</strong>
            <div style={{ marginTop: 8 }}>
              <span className={`badge ${balance.fiveDayObligation.isFulfilled ? 'badge-green' : 'badge-red'}`}>
                {balance.fiveDayObligation.isFulfilled ? '達成' : '未達'}
              </span>
              <span style={{ marginLeft: 8, fontSize: 13 }}>{balance.fiveDayObligation.message}</span>
            </div>
            {balance.fiveDayObligation.isSubject && (
              <div style={{ marginTop: 8, fontSize: 13, color: '#666' }}>
                取得済み: {balance.fiveDayObligation.usedDaysInPeriod}日 / 必要: {balance.fiveDayObligation.requiredDays}日
                {!balance.fiveDayObligation.isFulfilled && ` (あと${balance.fiveDayObligation.remainingToFulfill}日)`}
                <br />期限: {balance.fiveDayObligation.deadlineDate.slice(0, 10)}
              </div>
            )}
          </div>
        </>
      )}
    </div>
  );
}

import { useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Store } from '../types';

export default function StoresPage() {
  const [stores, setStores] = useState<Store[]>([]);
  const [name, setName] = useState(''); const [code, setCode] = useState('');
  const [address, setAddress] = useState(''); const [phone, setPhone] = useState('');
  const [error, setError] = useState('');

  const load = () => api.getStores().then(setStores).catch(e => setError(e.message));
  useEffect(() => { load(); }, []);

  const submit = async () => {
    try { await api.createStore({ name, code, address, phone }); setName(''); setCode(''); setAddress(''); setPhone(''); load(); }
    catch (e: any) { setError(e.message); }
  };

  return (
    <div>
      <h2 className="section-title">店舗マスタ</h2>
      <div className="form-row">
        <div className="form-group"><label>店舗名</label><input value={name} onChange={e => setName(e.target.value)} /></div>
        <div className="form-group"><label>コード</label><input value={code} onChange={e => setCode(e.target.value)} /></div>
        <div className="form-group"><label>住所</label><input value={address} onChange={e => setAddress(e.target.value)} /></div>
        <div className="form-group"><label>電話番号</label><input value={phone} onChange={e => setPhone(e.target.value)} /></div>
        <button className="btn btn-primary" onClick={submit}>追加</button>
      </div>
      {error && <p className="error">{error}</p>}
      <table>
        <thead><tr><th>ID</th><th>コード</th><th>店舗名</th><th>住所</th><th>電話番号</th><th>状態</th></tr></thead>
        <tbody>
          {stores.map(s => (
            <tr key={s.id}>
              <td>{s.id}</td><td>{s.code}</td><td>{s.name}</td><td>{s.address}</td><td>{s.phone}</td>
              <td><span className={`badge ${s.isActive ? 'badge-green' : 'badge-gray'}`}>{s.isActive ? '有効' : '無効'}</span></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

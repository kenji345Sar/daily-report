import { useState } from 'react';
import StoresPage from './pages/StoresPage';
import EmployeesPage from './pages/EmployeesPage';
import ShiftPatternsPage from './pages/ShiftPatternsPage';
import ShiftCalendarPage from './pages/ShiftCalendarPage';
import AttendancePage from './pages/AttendancePage';
import LeavePage from './pages/LeavePage';
import './App.css';

const tabs = [
  { key: 'shifts', label: 'シフト表' },
  { key: 'attendance', label: '勤怠/日報' },
  { key: 'leave', label: '有給休暇' },
  { key: 'employees', label: '従業員' },
  { key: 'stores', label: '店舗' },
  { key: 'patterns', label: 'シフトパターン' },
] as const;

type TabKey = (typeof tabs)[number]['key'];

function App() {
  const [activeTab, setActiveTab] = useState<TabKey>('shifts');

  return (
    <div className="app">
      <header className="app-header">
        <h1>日報管理システム</h1>
      </header>
      <nav className="tab-nav">
        {tabs.map((t) => (
          <button
            key={t.key}
            className={`tab-btn ${activeTab === t.key ? 'active' : ''}`}
            onClick={() => setActiveTab(t.key)}
          >
            {t.label}
          </button>
        ))}
      </nav>
      <main className="main-content">
        {activeTab === 'stores' && <StoresPage />}
        {activeTab === 'employees' && <EmployeesPage />}
        {activeTab === 'patterns' && <ShiftPatternsPage />}
        {activeTab === 'shifts' && <ShiftCalendarPage />}
        {activeTab === 'attendance' && <AttendancePage />}
        {activeTab === 'leave' && <LeavePage />}
      </main>
    </div>
  );
}

export default App;

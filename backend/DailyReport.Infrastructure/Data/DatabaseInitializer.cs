using Dapper;

namespace DailyReport.Infrastructure.Data;

public class DatabaseInitializer(DbConnectionFactory connectionFactory)
{
    public void Initialize()
    {
        using var connection = connectionFactory.CreateConnection();
        connection.Open();

        // 店舗テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS stores (
                id SERIAL PRIMARY KEY,
                name VARCHAR(100) NOT NULL,
                code VARCHAR(20) NOT NULL UNIQUE,
                address VARCHAR(200) NOT NULL DEFAULT '',
                phone VARCHAR(20) NOT NULL DEFAULT '',
                is_active BOOLEAN NOT NULL DEFAULT TRUE,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            )");

        // シフトパターンテーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS shift_patterns (
                id SERIAL PRIMARY KEY,
                name VARCHAR(100) NOT NULL,
                code VARCHAR(20) NOT NULL UNIQUE,
                start_time TIME NOT NULL,
                end_time TIME NOT NULL,
                break_minutes INTEGER NOT NULL DEFAULT 60,
                working_hours DECIMAL(4,2) NOT NULL,
                color VARCHAR(10) NOT NULL DEFAULT '#4A90D9',
                is_active BOOLEAN NOT NULL DEFAULT TRUE,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            )");

        // 従業員テーブル（store_id参照あり）
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS employees (
                id SERIAL PRIMARY KEY,
                name VARCHAR(100) NOT NULL,
                employee_number VARCHAR(50) NOT NULL UNIQUE,
                store_id INTEGER NOT NULL DEFAULT 1 REFERENCES stores(id),
                position VARCHAR(100) NOT NULL DEFAULT '',
                employment_type INTEGER NOT NULL DEFAULT 0,
                email VARCHAR(200) NOT NULL DEFAULT '',
                hire_date TIMESTAMP NOT NULL,
                is_active BOOLEAN NOT NULL DEFAULT TRUE,
                grant_basis INTEGER NOT NULL DEFAULT 0,
                hours_per_day DECIMAL(4,2) NOT NULL DEFAULT 8.00,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            )");

        // 有給付与テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS leave_grants (
                id SERIAL PRIMARY KEY,
                employee_id INTEGER NOT NULL REFERENCES employees(id),
                grant_date TIMESTAMP NOT NULL,
                expiry_date TIMESTAMP NOT NULL,
                granted_days DECIMAL(5,1) NOT NULL,
                used_days DECIMAL(5,2) NOT NULL DEFAULT 0,
                service_months INTEGER NOT NULL,
                created_at TIMESTAMP NOT NULL DEFAULT NOW()
            )");

        // 年次有給休暇テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS annual_leaves (
                id SERIAL PRIMARY KEY,
                employee_id INTEGER NOT NULL REFERENCES employees(id),
                start_date TIMESTAMP NOT NULL,
                end_date TIMESTAMP NOT NULL,
                leave_type INTEGER NOT NULL DEFAULT 0,
                status INTEGER NOT NULL DEFAULT 0,
                reason VARCHAR(500) NOT NULL DEFAULT '',
                days DECIMAL(5,2) NOT NULL,
                hours DECIMAL(4,2),
                created_at TIMESTAMP NOT NULL DEFAULT NOW(),
                approved_at TIMESTAMP
            )");

        // 祝日テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS holidays (
                id SERIAL PRIMARY KEY,
                date DATE NOT NULL UNIQUE,
                name VARCHAR(100) NOT NULL
            )");

        // シフト割当テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS shift_assignments (
                id SERIAL PRIMARY KEY,
                employee_id INTEGER NOT NULL REFERENCES employees(id),
                date DATE NOT NULL,
                shift_pattern_id INTEGER REFERENCES shift_patterns(id),
                note VARCHAR(500) NOT NULL DEFAULT '',
                created_at TIMESTAMP NOT NULL DEFAULT NOW(),
                updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
                UNIQUE (employee_id, date)
            )");

        // 勤怠記録テーブル
        connection.Execute(@"
            CREATE TABLE IF NOT EXISTS attendance_records (
                id SERIAL PRIMARY KEY,
                employee_id INTEGER NOT NULL REFERENCES employees(id),
                date DATE NOT NULL,
                status INTEGER NOT NULL DEFAULT 0,
                clock_in TIME,
                clock_out TIME,
                is_overnight BOOLEAN NOT NULL DEFAULT FALSE,
                break_minutes INTEGER NOT NULL DEFAULT 0,
                actual_working_hours DECIMAL(5,2) NOT NULL DEFAULT 0,
                late_minutes INTEGER NOT NULL DEFAULT 0,
                early_leave_minutes INTEGER NOT NULL DEFAULT 0,
                overtime_minutes INTEGER NOT NULL DEFAULT 0,
                work_description TEXT NOT NULL DEFAULT '',
                note TEXT NOT NULL DEFAULT '',
                created_at TIMESTAMP NOT NULL DEFAULT NOW(),
                updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
                UNIQUE (employee_id, date)
            )");

        // インデックス
        connection.Execute(@"
            CREATE INDEX IF NOT EXISTS idx_employees_store_id ON employees(store_id);
            CREATE INDEX IF NOT EXISTS idx_leave_grants_employee_id ON leave_grants(employee_id);
            CREATE INDEX IF NOT EXISTS idx_leave_grants_expiry ON leave_grants(expiry_date);
            CREATE INDEX IF NOT EXISTS idx_annual_leaves_employee_id ON annual_leaves(employee_id);
            CREATE INDEX IF NOT EXISTS idx_annual_leaves_status ON annual_leaves(status);
            CREATE INDEX IF NOT EXISTS idx_holidays_date ON holidays(date);
            CREATE INDEX IF NOT EXISTS idx_shift_assignments_employee ON shift_assignments(employee_id);
            CREATE INDEX IF NOT EXISTS idx_shift_assignments_date ON shift_assignments(date);
            CREATE INDEX IF NOT EXISTS idx_attendance_records_employee ON attendance_records(employee_id);
            CREATE INDEX IF NOT EXISTS idx_attendance_records_date ON attendance_records(date)");

        // --- シードデータ ---
        var storeCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM stores");
        if (storeCount == 0)
        {
            connection.Execute(@"
                INSERT INTO stores (name, code, address, phone) VALUES
                ('名古屋店', 'NGY', '愛知県名古屋市中区栄1-1-1', '052-111-2222'),
                ('梅田店', 'UMD', '大阪府大阪市北区梅田2-2-2', '06-333-4444'),
                ('銀座店', 'GNZ', '東京都中央区銀座3-3-3', '03-555-6666')");
        }

        var shiftCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM shift_patterns");
        if (shiftCount == 0)
        {
            connection.Execute(@"
                INSERT INTO shift_patterns (name, code, start_time, end_time, break_minutes, working_hours, color) VALUES
                ('早番', 'EARLY', '06:00', '15:00', 60, 8.00, '#4CAF50'),
                ('日勤', 'DAY', '09:00', '18:00', 60, 8.00, '#2196F3'),
                ('遅番', 'LATE', '13:00', '22:00', 60, 8.00, '#FF9800'),
                ('夜勤', 'NIGHT', '22:00', '07:00', 60, 8.00, '#9C27B0'),
                ('半日（午前）', 'HALF_AM', '09:00', '13:00', 0, 4.00, '#00BCD4'),
                ('半日（午後）', 'HALF_PM', '13:00', '17:00', 0, 4.00, '#009688')");
        }

        var empCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM employees");
        if (empCount == 0)
        {
            connection.Execute(@"
                INSERT INTO employees (name, employee_number, store_id, position, employment_type, email, hire_date, grant_basis, hours_per_day) VALUES
                ('田中太郎', 'EMP001', 1, '店長', 0, 'tanaka@example.com', '2020-04-01', 0, 8.00),
                ('佐藤花子', 'EMP002', 1, '副店長', 0, 'sato@example.com', '2021-04-01', 0, 8.00),
                ('鈴木一郎', 'EMP003', 2, 'スタッフ', 0, 'suzuki@example.com', '2022-04-01', 0, 8.00)");

            connection.Execute(@"
                INSERT INTO leave_grants (employee_id, grant_date, expiry_date, granted_days, used_days, service_months) VALUES
                (1, '2024-10-01', '2026-10-01', 18, 5, 54),
                (1, '2025-10-01', '2027-10-01', 20, 2, 66),
                (2, '2024-10-01', '2026-10-01', 16, 3, 42),
                (2, '2025-10-01', '2027-10-01', 18, 0, 54),
                (3, '2024-10-01', '2026-10-01', 12, 4, 30),
                (3, '2025-10-01', '2027-10-01', 14, 1, 42)");
        }

        var holidayCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM holidays");
        if (holidayCount == 0)
        {
            connection.Execute(@"
                INSERT INTO holidays (date, name) VALUES
                ('2025-01-01','元日'),('2025-01-13','成人の日'),('2025-02-11','建国記念の日'),
                ('2025-02-23','天皇誕生日'),('2025-02-24','振替休日'),('2025-03-20','春分の日'),
                ('2025-04-29','昭和の日'),('2025-05-03','憲法記念日'),('2025-05-04','みどりの日'),
                ('2025-05-05','こどもの日'),('2025-05-06','振替休日'),('2025-07-21','海の日'),
                ('2025-08-11','山の日'),('2025-09-15','敬老の日'),('2025-09-23','秋分の日'),
                ('2025-10-13','スポーツの日'),('2025-11-03','文化の日'),('2025-11-23','勤労感謝の日'),
                ('2025-11-24','振替休日'),
                ('2026-01-01','元日'),('2026-01-12','成人の日'),('2026-02-11','建国記念の日'),
                ('2026-02-23','天皇誕生日'),('2026-03-20','春分の日'),('2026-04-29','昭和の日'),
                ('2026-05-03','憲法記念日'),('2026-05-04','みどりの日'),('2026-05-05','こどもの日'),
                ('2026-05-06','振替休日'),('2026-07-20','海の日'),('2026-08-11','山の日'),
                ('2026-09-21','敬老の日'),('2026-09-23','秋分の日'),('2026-10-12','スポーツの日'),
                ('2026-11-03','文化の日'),('2026-11-23','勤労感謝の日')");
        }
    }
}

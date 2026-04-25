# 日報システム ER図

```mermaid
erDiagram
    stores {
        serial id PK
        varchar name "店舗名"
        varchar code UK "店舗コード"
        varchar address "住所"
        varchar phone "電話番号"
        boolean is_active "有効フラグ"
        timestamp created_at "作成日時"
    }

    employees {
        serial id PK
        varchar name "従業員名"
        varchar employee_number UK "社員番号"
        integer store_id FK "所属店舗"
        varchar position "役職"
        integer employment_type "0:正社員 1:契約 2:パート"
        varchar email "メールアドレス"
        timestamp hire_date "入社日"
        boolean is_active "有効フラグ"
        integer grant_basis "付与基準 0:入社日 1:一斉"
        decimal hours_per_day "所定労働時間"
        timestamp created_at "作成日時"
    }

    shift_patterns {
        serial id PK
        varchar name "パターン名"
        varchar code UK "パターンコード"
        time start_time "開始時刻"
        time end_time "終了時刻"
        integer break_minutes "休憩(分)"
        decimal working_hours "実働時間"
        varchar color "表示色"
        boolean is_active "有効フラグ"
        timestamp created_at "作成日時"
    }

    shift_assignments {
        serial id PK
        integer employee_id FK "従業員"
        date date "日付"
        integer shift_pattern_id FK "シフトパターン(null=休み)"
        varchar note "メモ"
        timestamp created_at "作成日時"
        timestamp updated_at "更新日時"
    }

    attendance_records {
        serial id PK
        integer employee_id FK "従業員"
        date date "日付"
        integer status "0:出勤 1:欠勤 2:有給 3:遅刻 4:早退"
        time clock_in "出勤時刻"
        time clock_out "退勤時刻"
        integer break_minutes "休憩(分)"
        decimal actual_working_hours "実働時間"
        integer late_minutes "遅刻(分)"
        integer early_leave_minutes "早退(分)"
        integer overtime_minutes "残業(分)"
        text work_description "業務内容"
        text note "備考"
        timestamp created_at "作成日時"
        timestamp updated_at "更新日時"
    }

    leave_grants {
        serial id PK
        integer employee_id FK "従業員"
        timestamp grant_date "付与日"
        timestamp expiry_date "失効日(付与日+2年)"
        decimal granted_days "付与日数"
        decimal used_days "消化済み日数"
        integer service_months "付与時の勤続月数"
        timestamp created_at "作成日時"
    }

    annual_leaves {
        serial id PK
        integer employee_id FK "従業員"
        timestamp start_date "開始日"
        timestamp end_date "終了日"
        integer leave_type "0:全日 1:午前半休 2:午後半休 3:時間休"
        integer status "0:申請中 1:承認 2:却下 3:取消"
        varchar reason "事由"
        decimal days "消化日数"
        decimal hours "時間休の時間数"
        timestamp created_at "申請日時"
        timestamp approved_at "承認日時"
    }

    holidays {
        serial id PK
        date date UK "日付"
        varchar name "祝日名"
    }

    stores ||--o{ employees : "所属"
    employees ||--o{ shift_assignments : "シフト割当"
    shift_patterns ||--o{ shift_assignments : "パターン"
    employees ||--o{ attendance_records : "勤怠記録"
    employees ||--o{ leave_grants : "有給付与"
    employees ||--o{ annual_leaves : "有給申請"
```

## リレーション

| 親テーブル | 子テーブル | 関係 | FK |
|-----------|-----------|------|-----|
| stores | employees | 1:N | employees.store_id → stores.id |
| employees | shift_assignments | 1:N | shift_assignments.employee_id → employees.id |
| shift_patterns | shift_assignments | 1:N | shift_assignments.shift_pattern_id → shift_patterns.id |
| employees | attendance_records | 1:N | attendance_records.employee_id → employees.id |
| employees | leave_grants | 1:N | leave_grants.employee_id → employees.id |
| employees | annual_leaves | 1:N | annual_leaves.employee_id → employees.id |

## 独立テーブル

| テーブル | 用途 |
|---------|------|
| holidays | 祝日マスタ（営業日計算でアプリ層から参照） |

## ユニーク制約

| テーブル | カラム | 用途 |
|---------|--------|------|
| shift_assignments | (employee_id, date) | 同一従業員×同一日に重複シフト不可 |
| attendance_records | (employee_id, date) | 同一従業員×同一日に重複勤怠不可 |

# 勤怠 / 日報 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → 月次勤怠一覧とサマリーが表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 従業員と年月を選択すると、勤怠一覧テーブルとサマリーカードが表示される |
| フロント | `frontend/src/pages/AttendancePage.tsx` の `useEffect` |
| API | `GET /api/employees` + `GET /api/attendances` + `GET /api/attendances/summary` |

**処理の流れ:**
```
画面表示
  → フロント: api.getEmployees() → 従業員ドロップダウンを設定（先頭を自動選択）

従業員または年月が変わった時
  → フロント: api.getAttendances(empId, year, month)
    → API: GET /api/attendances?employeeId=1&year=2026&month=4
      → UseCase: GetAttendancesUseCase.ExecuteAsync(employeeId, year, month)
        1. IEmployeeRepository.GetByIdAsync(employeeId) → 従業員名取得
        2. IAttendanceRecordRepository.GetByEmployeeMonthAsync(employeeId, year, month)
           → SQL: SELECT ... FROM attendance_records WHERE employee_id AND date BETWEEN ...
        3. AttendanceRecordDto にマッピング（ステータス名、時刻のHH:mm変換）
    → API: JSON返却
  → フロント: 勤怠テーブルに表示（バッジ色: 緑=出勤、赤=欠勤、青=有給、黄=明け）

  → フロント: api.getAttendanceSummary(empId, year, month)
    → API: GET /api/attendances/summary?...
      → UseCase: GetMonthlyAttendanceSummaryUseCase.ExecuteAsync(employeeId, year, month)
        1. 勤怠レコード取得
        2. シフト割当取得 → 出勤予定日数・予定労働時間を計算
        3. 出勤日/欠勤日/有給日/明け日/遅刻合計/早退合計/残業合計を集計
    → API: JSON返却
  → フロント: サマリーカードに表示（遅刻は赤、明けはオレンジ）
```

**UseCase → リポジトリ対応:**

| UseCase | ファイル | リポジトリ |
|---------|--------|----------|
| GetAttendancesUseCase | `Application/UseCases/Attendances/AttendanceUseCases.cs` | IAttendanceRecordRepository, IEmployeeRepository |
| GetMonthlyAttendanceSummaryUseCase | 同上 | IAttendanceRecordRepository, IShiftAssignmentRepository, IShiftPatternRepository, IEmployeeRepository |

---

### 2. 「登録」ボタンをクリック → 日報が登録される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 日付・出退勤・業務内容を入力して「登録」を押すと日報が記録される |
| フロント | `AttendancePage.tsx` → `submit()` → `api.createAttendance(...)` |
| API | `POST /api/attendances` |
| コントローラー | `Api/Controllers/AttendancesController.cs` → `Create()` |
| UseCase | `Application/UseCases/Attendances/AttendanceUseCases.cs` → `CreateAttendanceUseCase` |

**処理の流れ:**
```
「登録」ボタンクリック
  → フロント: api.createAttendance({ employeeId, date, clockIn, clockOut, breakMinutes, status, workDescription, note })
    → API: POST /api/attendances
      → UseCase: CreateAttendanceUseCase.ExecuteAsync(dto)

        ステップ1: 事前チェック
        1. IEmployeeRepository.GetByIdAsync(employeeId)
           → なければ KeyNotFoundException（404）
        2. IAttendanceRecordRepository.GetByEmployeeDateAsync(employeeId, date)
           → 既に登録済みなら InvalidOperationException（409）

        ステップ2: 勤怠レコード生成
        3a. ステータス=出勤の場合:
            → AttendanceRecord.CreatePresent(employeeId, date, clockIn, clockOut, breakMinutes, ...)
            →（ドメインエンティティ: Domain/Attendance/AttendanceRecord.cs）
            → 実働時間を自動計算: (退勤 - 出勤) - 休憩
            → 日跨ぎ判定: 退勤 ≤ 出勤 → IsOvernight=true → +24時間で計算
        3b. ステータス=欠勤/有給/明けの場合:
            → AttendanceRecord.CreateAbsent(employeeId, date, note, ...)

        ステップ3: シフトとの差異計算
        4. IShiftAssignmentRepository.GetByEmployeeDateAsync(employeeId, date)
           → 当日のシフトを取得
        5. IShiftPatternRepository.GetByIdAsync(shiftPatternId)
           → シフトパターンの開始・終了時刻を取得
        6. AttendanceRecord.CalculateDifference(shiftStart, shiftEnd)
           →（ドメインエンティティ: Domain/Attendance/AttendanceRecord.cs）
           → 遅刻(分) = 出勤時刻 - シフト開始（出勤が遅い場合）
           → 早退(分) = シフト終了 - 退勤時刻（退勤が早い場合）
           → 残業(分) = 退勤時刻 - シフト終了（退勤が遅い場合）
           → 夜勤シフトとの比較も日跨ぎ対応

        ステップ4: 永続化
        7. IAttendanceRecordRepository.AddAsync(record)

        ステップ5: 明け休みポリシー判定（日跨ぎの場合のみ）
        8. OvernightRestService.Evaluate(record, nextDayExisting)
           →（ドメインサービス: Domain/Attendance/OvernightRestService.cs）
           → 内部で OvernightRestPolicy（Domain/Attendance/OvernightRestPolicy.cs）を使用
           → 退勤 ≤ 00:30 → 翌日勤務可
           → 00:30 < 退勤 < 05:00 → 翌日休み推奨（警告）
           → 退勤 ≥ 05:00 → 翌日明け休み必須
              → ドメインサービスが翌日の「明け」レコードを自動生成
              → IAttendanceRecordRepository.AddAsync(restRecord) で永続化

      → UseCase: CreateAttendanceResultDto を返却（id + 明け休み情報）
    → API: 201 Created

  → フロント: レスポンスの overnightRest を確認
     → ある場合: 通知エリアに表示
        - 翌日勤務可 → 緑背景の通知
        - 翌日休み推奨 → 緑背景の通知（警告）
        - 翌日明け休み必須 → オレンジ背景 + 「翌日の『明け』が自動登録されました。」
     → ない場合: 通知なし
  → フロント: 日付・業務内容をクリア
  → フロント: api.getAttendances() + api.getAttendanceSummary() で一覧とサマリーを再読み込み
```

**エラー時:**
```
  → 同一日に登録済み → 409「yyyy/MM/ddの勤怠は既に登録済みです。」
  → 明け休み必須＋翌日に出勤あり → 409「退勤HH:mmは05:00以降のため、翌日は明け休みが必要ですが、既に出勤が登録されています。」
  → 従業員不在 → 404「従業員ID X が見つかりません。」
  → フロント: 赤文字でエラーメッセージを表示
```

---

### 3. 日報の修正（※画面UI未実装）

| 項目 | 内容 |
|------|------|
| API | `PUT /api/attendances/{id}` |
| UseCase | `AttendanceUseCases.cs` → `UpdateAttendanceUseCase` |
| ドメイン | `AttendanceRecord.Update()` → 日跨ぎフラグ再判定、実働時間再計算 |
| ドメイン | `AttendanceRecord.CalculateDifference()` → シフト差異を再計算 |

---

## テーブル定義

```sql
CREATE TABLE attendance_records (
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
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/AttendancePage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getAttendances()`, `getAttendanceSummary()`, `createAttendance()`, `updateAttendance()` |
| コントローラー | `backend/DailyReport.Api/Controllers/AttendancesController.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Attendances/AttendanceUseCases.cs` |
| DTO | `backend/DailyReport.Application/Dtos/AttendanceRecordDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/Attendance/AttendanceRecord.cs` |
| ドメイン列挙型 | `backend/DailyReport.Domain/Attendance/AttendanceStatus.cs` |
| ドメインサービス | `backend/DailyReport.Domain/Attendance/OvernightRestService.cs` |
| ドメインポリシー | `backend/DailyReport.Domain/Attendance/OvernightRestPolicy.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/Attendance/IAttendanceRecordRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/AttendanceRecordRepository.cs` |

# シフト表 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → 月間シフト表が表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 店舗と年月を選択すると、従業員×日付のシフトカレンダーが表示される |
| フロント | `frontend/src/pages/ShiftCalendarPage.tsx` の `useEffect` |
| API | `GET /api/stores` + `GET /api/shift-patterns` + `GET /api/shifts/monthly` |
| UseCase | `GetMonthlyShiftTableUseCase` |

**処理の流れ:**
```
画面表示
  → フロント: api.getStores() → 店舗ドロップダウンを設定（先頭を自動選択）
  → フロント: api.getShiftPatterns() → パターン一覧をキャッシュ（セルの色表示用）
  → フロント: api.getMonthlyShift(storeId, year, month)
    → API: GET /api/shifts/monthly?storeId=1&year=2026&month=4
      → UseCase: GetMonthlyShiftTableUseCase.ExecuteAsync(storeId, year, month)
        1. IStoreRepository.GetByIdAsync(storeId) → 店舗名取得
        2. IEmployeeRepository.GetByStoreIdAsync(storeId) → 有効な従業員取得
        3. IShiftPatternRepository.GetAllAsync() → パターン一覧取得
        4. IShiftAssignmentRepository.GetByStoreMonthAsync(storeId, year, month)
           → SQL: SELECT ... FROM shift_assignments JOIN employees WHERE store_id = @StoreId AND date BETWEEN ...
        5. 従業員×日付のグリッドに組み立て（MonthlyShiftTableDto）
    → API: JSON返却
  → フロント: カレンダーテーブルを描画
     - ヘッダー: 日付+曜日（土=青、日=赤）
     - セル: パターンコード + パターン色で背景・文字色
     - 未割当: 「-」グレー表示
     - 従業員なし: 「この店舗に従業員が配属されていません」
```

**店舗・年月を変更した時:**
```
  → フロント: storeId または year/month の state 変更
  → useEffect が再発火 → api.getMonthlyShift() で再取得
  → テーブルが再描画される
```

---

### 2. シフトセルをクリック → 編集カードが表示される → 「保存」で登録される

| 項目 | 内容 |
|------|------|
| 画面の動作 | セルをクリック→パターン選択→保存でシフトが登録/変更される |
| フロント | `ShiftCalendarPage.tsx` → `handleCellClick()` → `saveShift()` → `api.upsertShift()` |
| API | `POST /api/shifts` |
| コントローラー | `Api/Controllers/ShiftsController.cs` → `Upsert()` |
| UseCase | `Application/UseCases/Shifts/ShiftUseCases.cs` → `UpsertShiftUseCase` |
| ドメイン | `Domain/Shift/ShiftAssignment.cs` → `Create()` / `Update()` |
| リポジトリ | `Infrastructure/Repositories/ShiftAssignmentRepository.cs` → `UpsertAsync()` |

**処理の流れ:**
```
セルをクリック
  → フロント: editEmpId, editDate, editPatternId を state にセット
  → 編集カードが表示される（従業員名 - 日付、パターンドロップダウン）

パターンを選択して「保存」クリック
  → フロント: api.upsertShift({ employeeId, date, shiftPatternId, note:"" })
    → API: POST /api/shifts
      → UseCase: UpsertShiftUseCase.ExecuteAsync(dto)
        1. IShiftAssignmentRepository.GetByEmployeeDateAsync(employeeId, date)
           → 既存のシフトがあるか確認
        2a. 既存あり → ShiftAssignment.Update(shiftPatternId, note, now)
        2b. 既存なし → ShiftAssignment.Create(employeeId, date, shiftPatternId, note, now)
           → バリデーション: 従業員IDは必須
        3. IShiftAssignmentRepository.UpsertAsync(assignment)
           → SQL: INSERT ... ON CONFLICT (employee_id, date) DO UPDATE
    → API: 204 No Content
  → フロント: 編集カードを閉じる（editEmpId = null）
  → フロント: api.getMonthlyShift() でシフト表を再読み込み

「キャンセル」クリック
  → フロント: editEmpId = null → 編集カードが閉じる（APIは呼ばない）
```

---

### 3. シフト一括登録（※画面UI未実装）

| 項目 | 内容 |
|------|------|
| API | `POST /api/shifts/bulk` |
| UseCase | `ShiftUseCases.cs` → `BulkUpsertShiftUseCase` |
| 処理 | 複数のシフトを1トランザクションで処理。各シフトに `ShiftAssignment.Create()` を適用 |

---

## テーブル定義

```sql
CREATE TABLE shift_assignments (
    id SERIAL PRIMARY KEY,
    employee_id INTEGER NOT NULL REFERENCES employees(id),
    date DATE NOT NULL,
    shift_pattern_id INTEGER REFERENCES shift_patterns(id),
    note VARCHAR(500) NOT NULL DEFAULT '',
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    UNIQUE (employee_id, date)
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/ShiftCalendarPage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getMonthlyShift()`, `upsertShift()`, `bulkUpsertShift()` |
| コントローラー | `backend/DailyReport.Api/Controllers/ShiftsController.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Shifts/ShiftUseCases.cs` |
| DTO | `backend/DailyReport.Application/Dtos/ShiftAssignmentDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/Shift/ShiftAssignment.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/Shift/IShiftAssignmentRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/ShiftAssignmentRepository.cs` |

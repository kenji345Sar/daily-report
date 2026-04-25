# シフトパターンマスタ 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → パターン一覧が表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 登録済みのシフトパターンがテーブルに一覧表示される |
| フロント | `frontend/src/pages/ShiftPatternsPage.tsx` の `useEffect` → `api.getShiftPatterns()` |
| API | `GET /api/shift-patterns` |
| コントローラー | `Api/Controllers/ShiftPatternsController.cs` → `GetAll()` |
| UseCase | `Application/UseCases/ShiftPatterns/ShiftPatternUseCases.cs` → `GetShiftPatternsUseCase` |
| リポジトリ | `Infrastructure/Repositories/ShiftPatternRepository.cs` → `GetAllAsync()` |
| テーブル | `shift_patterns` |

**処理の流れ:**
```
画面表示
  → フロント: api.getShiftPatterns()
    → API: GET /api/shift-patterns
      → UseCase: GetShiftPatternsUseCase.ExecuteAsync()
        → Repository: IShiftPatternRepository.GetAllAsync()
          → SQL: SELECT ... FROM shift_patterns ORDER BY code
      → UseCase: ShiftPatternDto にマッピング（startTime/endTimeをHH:mm文字列に変換）
    → API: JSON返却
  → フロント: テーブルに表示
```

---

### 2. 「追加」ボタンをクリック → パターンが登録される

| 項目 | 内容 |
|------|------|
| 画面の動作 | フォームに入力して「追加」を押すと、新しいパターンが登録される |
| フロント | `ShiftPatternsPage.tsx` → `submit()` → `api.createShiftPattern(form)` |
| API | `POST /api/shift-patterns` |
| コントローラー | `ShiftPatternsController.cs` → `Create()` |
| UseCase | `ShiftPatternUseCases.cs` → `CreateShiftPatternUseCase` |
| ドメイン | `Domain/ShiftPattern/ShiftPattern.cs` → `ShiftPattern.Create()` |
| リポジトリ | `ShiftPatternRepository.cs` → `AddAsync()` |

**処理の流れ:**
```
「追加」ボタンクリック
  → フロント: api.createShiftPattern({ name, code, startTime, endTime, breakMinutes, color })
    → API: POST /api/shift-patterns
      → UseCase: CreateShiftPatternUseCase.ExecuteAsync(dto)
        1. TimeOnly.Parse(dto.StartTime) で時刻に変換
        2. TimeOnly.Parse(dto.EndTime) で時刻に変換
        3. ShiftPattern.Create(name, code, start, end, breakMinutes, color, now)
           → バリデーション: パターン名は必須、コードは必須、休憩は0以上
           → 自動計算: 実働時間 = (終了 - 開始) - 休憩
           → 日跨ぎ: 終了 < 開始なら +24時間で計算
        4. Repository.AddAsync(pattern) で永続化
      → UseCase: ShiftPatternDto を返却
    → API: 201 Created
  → フロント: フォームのパターン名・コードをクリア
  → フロント: api.getShiftPatterns() で一覧を再読み込み
```

**エラー時:**
```
  → API: 400 Bad Request（バリデーションエラー）
  → フロント: 赤文字でエラーメッセージを表示
```

---

### 3. パターンの更新（※画面UI未実装）

| 項目 | 内容 |
|------|------|
| API | `PUT /api/shift-patterns/{id}` |
| UseCase | `ShiftPatternUseCases.cs` → `UpdateShiftPatternUseCase` |
| ドメイン | `ShiftPattern.cs` → `ShiftPattern.Update()` → 実働時間を再計算 |

---

## テーブル定義

```sql
CREATE TABLE shift_patterns (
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
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/ShiftPatternsPage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getShiftPatterns()`, `createShiftPattern()` |
| コントローラー | `backend/DailyReport.Api/Controllers/ShiftPatternsController.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/ShiftPatterns/ShiftPatternUseCases.cs` |
| DTO | `backend/DailyReport.Application/Dtos/ShiftPatternDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/ShiftPattern/ShiftPattern.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/ShiftPattern/IShiftPatternRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/ShiftPatternRepository.cs` |

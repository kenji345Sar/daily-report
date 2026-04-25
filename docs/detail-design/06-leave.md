# 有給休暇 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → 有給残数と5日取得義務が表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 従業員を選択すると、残日数カードと5日取得義務カードが表示される |
| フロント | `frontend/src/pages/LeavePage.tsx` の `useEffect` |
| API | `GET /api/employees` + `GET /api/leave-balance` |
| UseCase | `Application/UseCases/LeaveBalance/GetLeaveBalanceUseCase.cs` |

**処理の流れ:**
```
画面表示
  → フロント: api.getEmployees() → 従業員ドロップダウンを設定（先頭を自動選択）

従業員が変わった時
  → フロント: api.getLeaveBalance(empId)
    → API: GET /api/leave-balance?employeeId=1
      → UseCase: GetLeaveBalanceUseCase.ExecuteAsync(employeeId)

        残数計算:
        1. ILeaveGrantRepository.GetActiveGrantsAsync(employeeId, now)
           → 有効（未失効）な付与を取得
        2. LeaveBalanceService.CalculateRemainingDays(activeGrants)
           →（ドメインサービス: Domain/Shared/Services/LeaveBalanceService.cs）
           → 各付与の (GrantedDays - UsedDays) を合算

        5日取得義務チェック:
        3. ILeaveGrantRepository.GetByEmployeeIdAsync(employeeId)
           → 全付与を取得 → 直近の付与を特定
        4. LeaveBalanceService.CheckFiveDayObligation(latestGrant, leaves, now)
           → 年10日以上付与 → 対象
           → 付与日〜1年以内の取得日数を集計 → 5日に達しているか判定

        時間休使用状況:
        5. LeaveBalanceService.CalculateHourlyLeaveUsedDays(leaves, grantStart, grantEnd)
           → 時間休の使用日数を集計 → 年5日分の残りを計算

      → UseCase: LeaveBalanceDto を返却
    → API: JSON返却

  → フロント: 残数カード表示（残日数=緑、付与合計、使用済み、時間休残）
  → フロント: 5日取得義務カード表示
     → 達成: 緑バッジ「達成」+ メッセージ
     → 未達: 赤バッジ「未達」+ メッセージ + あとX日 + 期限日
     → 対象外: 「年10日未満の付与のため、対象外です。」
```

---

### 2. 有給申請（※画面UI未実装・API経由で操作）

| 項目 | 内容 |
|------|------|
| API | `POST /api/annual-leaves` |
| UseCase | `Application/UseCases/AnnualLeaves/CreateAnnualLeaveUseCase.cs` |

**処理の流れ:**
```
有給申請
  → API: POST /api/annual-leaves
    → UseCase: CreateAnnualLeaveUseCase.ExecuteAsync(dto)

      ステップ1: 休暇レコード生成
      1. IEmployeeRepository.GetByIdAsync(employeeId) → 従業員確認
      2. IHolidayRepository.GetByRangeAsync(startDate, endDate) → 祝日取得
      3a. 全日/半休の場合:
          → AnnualLeave.Create(employeeId, startDate, endDate, leaveType, reason, now, holidays)
          →（ドメインエンティティ: Domain/AnnualLeave/AnnualLeave.cs）
          → BusinessDayCalculator.CountBusinessDays() で営業日ベースの日数計算
          →（ドメインサービス: Domain/Shared/Services/BusinessDayCalculator.cs）
      3b. 時間休の場合:
          → AnnualLeave.CreateHourly(employeeId, date, hours, hoursPerDay, reason, now, holidays)
          → 日数 = 時間数 ÷ 所定労働時間

      ステップ2: 時間休の上限チェック（時間休の場合のみ）
      4. LeaveBalanceService.EnsureHourlyLeaveWithinLimit(leaves, latestGrant, newDays)
         →（ドメインサービス: Domain/Shared/Services/LeaveBalanceService.cs）
         → 年5日分を超えたら InvalidOperationException

      ステップ3: 残数チェック + FIFO消化
      5. ILeaveGrantRepository.GetActiveGrantsAsync(employeeId, now) → 有効な付与取得
      6. LeaveBalanceService.ValidateAndConsume(activeGrants, days)
         → 残日数不足なら InvalidOperationException
         → 古い付与から順に消化（FIFO）→ 各Grantの UsedDays を更新
      7. ILeaveGrantRepository.UpdateAsync(grant) ※消化されたGrant分

      ステップ4: 永続化
      8. IAnnualLeaveRepository.AddAsync(leave)
```

---

### 3. 有給の承認・却下・取消（※画面UI未実装・API経由で操作）

| 操作 | API | UseCase | ファイルパス | ドメインメソッド | ルール |
|------|-----|---------|------------|------------|--------|
| 承認 | `POST /api/annual-leaves/{id}/approve` | ApproveAnnualLeaveUseCase | `Application/UseCases/AnnualLeaves/ApproveAnnualLeaveUseCase.cs` | `AnnualLeave.Approve()` | 申請中のみ可 |
| 却下 | `POST /api/annual-leaves/{id}/reject` | RejectAnnualLeaveUseCase | `Application/UseCases/AnnualLeaves/RejectAnnualLeaveUseCase.cs` | `AnnualLeave.Reject()` | 申請中のみ可 |
| 取消 | `POST /api/annual-leaves/{id}/cancel` | CancelAnnualLeaveUseCase | `Application/UseCases/AnnualLeaves/CancelAnnualLeaveUseCase.cs` | `AnnualLeave.Cancel()` | 申請中/承認済みのみ可 |

---

### 4. 法定付与の実行（※画面UI未実装・API経由で操作）

| 項目 | 内容 |
|------|------|
| API | `POST /api/leave-grants/execute?employeeId={id}&asOf={date}` |
| UseCase | `Application/UseCases/LeaveGrants/GrantLeaveUseCase.cs` |

**処理の流れ:**
```
法定付与
  → UseCase: GrantLeaveUseCase.ExecuteAsync(employeeId, asOf)
    1. IEmployeeRepository.GetByIdAsync(employeeId) → 入社日・付与基準を取得
    2. ILeaveGrantRepository.GetByEmployeeIdAsync(employeeId) → 既存付与取得
    3. LeaveGrantPolicy.FindPendingGrants(hireDate, grantBasis, asOf, existingGrants)
       →（ドメインポリシー: Domain/LeaveGrant/LeaveGrantPolicy.cs）
       → 法定スケジュールと既存付与を比較 → 未付与分を抽出
    4. LeaveGrant.Create(employeeId, grantDate, days, serviceMonths, now) ※各未付与分
       →（ドメインエンティティ: Domain/LeaveGrant/LeaveGrant.cs）
       → 失効日 = 付与日 + 2年
    5. ILeaveGrantRepository.AddAsync(grant) で永続化
```

---

### 5. その他の照会API（※画面UI未実装）

| API | UseCase | ファイル | 説明 |
|-----|---------|--------|------|
| `GET /api/leave-grants?employeeId&asOf` | GetLeaveGrantsUseCase | `Application/UseCases/LeaveGrants/GetLeaveGrantsUseCase.cs` | 付与履歴＋将来予定 |
| `GET /api/annual-leaves?employeeId` | GetAnnualLeavesUseCase | `Application/UseCases/AnnualLeaves/GetAnnualLeavesUseCase.cs` | 有給一覧 |
| `GET /api/annual-leaves/monthly?...` | GetMonthlyLeaveDaysUseCase | `Application/UseCases/AnnualLeaves/GetMonthlyLeaveDaysUseCase.cs` | 月別取得日数（月跨ぎ按分） |
| `GET /api/annual-leaves/overview?...` | GetEmployeeLeaveOverviewUseCase | `Application/UseCases/AnnualLeaves/GetEmployeeLeaveOverviewUseCase.cs` | 有給概要一括取得 |
| `GET /api/holidays?year` | GetHolidaysUseCase | `Application/UseCases/Holidays/HolidayUseCases.cs` | 祝日一覧 |
| `POST /api/holidays` | CreateHolidayUseCase | 同上 | 祝日登録 |
| `DELETE /api/holidays/{id}` | DeleteHolidayUseCase | 同上 | 祝日削除 |

---

## テーブル定義

```sql
CREATE TABLE annual_leaves (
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
);

CREATE TABLE leave_grants (
    id SERIAL PRIMARY KEY,
    employee_id INTEGER NOT NULL REFERENCES employees(id),
    grant_date TIMESTAMP NOT NULL,
    expiry_date TIMESTAMP NOT NULL,
    granted_days DECIMAL(5,1) NOT NULL,
    used_days DECIMAL(5,2) NOT NULL DEFAULT 0,
    service_months INTEGER NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE TABLE holidays (
    id SERIAL PRIMARY KEY,
    date DATE NOT NULL UNIQUE,
    name VARCHAR(100) NOT NULL
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/LeavePage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getLeaveBalance()` |
| コントローラー | `backend/DailyReport.Api/Controllers/AnnualLeavesController.cs` |
| コントローラー | `backend/DailyReport.Api/Controllers/LeaveGrantsController.cs` |
| コントローラー | `backend/DailyReport.Api/Controllers/LeaveBalanceController.cs` |
| コントローラー | `backend/DailyReport.Api/Controllers/HolidaysController.cs` |
| UseCase（残数） | `backend/DailyReport.Application/UseCases/LeaveBalance/GetLeaveBalanceUseCase.cs` |
| UseCase（申請） | `backend/DailyReport.Application/UseCases/AnnualLeaves/CreateAnnualLeaveUseCase.cs` |
| UseCase（承認） | `backend/DailyReport.Application/UseCases/AnnualLeaves/ApproveAnnualLeaveUseCase.cs` |
| UseCase（却下） | `backend/DailyReport.Application/UseCases/AnnualLeaves/RejectAnnualLeaveUseCase.cs` |
| UseCase（取消） | `backend/DailyReport.Application/UseCases/AnnualLeaves/CancelAnnualLeaveUseCase.cs` |
| UseCase（一覧） | `backend/DailyReport.Application/UseCases/AnnualLeaves/GetAnnualLeavesUseCase.cs` |
| UseCase（月別） | `backend/DailyReport.Application/UseCases/AnnualLeaves/GetMonthlyLeaveDaysUseCase.cs` |
| UseCase（概要） | `backend/DailyReport.Application/UseCases/AnnualLeaves/GetEmployeeLeaveOverviewUseCase.cs` |
| UseCase（付与） | `backend/DailyReport.Application/UseCases/LeaveGrants/GrantLeaveUseCase.cs` |
| UseCase（付与履歴） | `backend/DailyReport.Application/UseCases/LeaveGrants/GetLeaveGrantsUseCase.cs` |
| UseCase（祝日） | `backend/DailyReport.Application/UseCases/Holidays/HolidayUseCases.cs` |
| DTO | `backend/DailyReport.Application/Dtos/LeaveBalanceDto.cs` |
| DTO | `backend/DailyReport.Application/Dtos/AnnualLeaveDto.cs` |
| DTO | `backend/DailyReport.Application/Dtos/LeaveGrantDto.cs` |
| DTO | `backend/DailyReport.Application/Dtos/MonthlyLeaveDto.cs` |
| DTO | `backend/DailyReport.Application/Dtos/EmployeeLeaveOverviewDto.cs` |
| DTO | `backend/DailyReport.Application/Dtos/HolidayDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/AnnualLeave/AnnualLeave.cs` |
| ドメイン列挙型 | `backend/DailyReport.Domain/AnnualLeave/LeaveType.cs` |
| ドメイン列挙型 | `backend/DailyReport.Domain/AnnualLeave/LeaveStatus.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/LeaveGrant/LeaveGrant.cs` |
| ドメイン列挙型 | `backend/DailyReport.Domain/LeaveGrant/GrantBasis.cs` |
| ドメインポリシー | `backend/DailyReport.Domain/LeaveGrant/LeaveGrantPolicy.cs` |
| ドメインサービス | `backend/DailyReport.Domain/Shared/Services/LeaveBalanceService.cs` |
| ドメインサービス | `backend/DailyReport.Domain/Shared/Services/BusinessDayCalculator.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/Shared/Holiday/Holiday.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/AnnualLeave/IAnnualLeaveRepository.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/LeaveGrant/ILeaveGrantRepository.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/Shared/Holiday/IHolidayRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/AnnualLeaveRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/LeaveGrantRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/HolidayRepository.cs` |

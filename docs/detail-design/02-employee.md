# 従業員マスタ 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → 従業員一覧が表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 全従業員がテーブルに一覧表示される。店舗名・雇用形態名も表示される |
| フロント | `frontend/src/pages/EmployeesPage.tsx` の `useEffect` → `api.getEmployees()` + `api.getStores()` |
| API | `GET /api/employees` |
| コントローラー | `Api/Controllers/EmployeesController.cs` → `GetAll()` |
| UseCase | `Application/UseCases/Employees/GetEmployeesUseCase.cs` |
| リポジトリ | `Infrastructure/Repositories/EmployeeRepository.cs` → `GetAllAsync()` |
| テーブル | `employees` JOIN `stores` |

**処理の流れ:**
```
画面表示
  → フロント: api.getEmployees() と api.getStores() を同時に呼び出す
    → API: GET /api/employees
      → UseCase: GetEmployeesUseCase.ExecuteAsync()
        1. IEmployeeRepository.GetAllAsync() で従業員取得
        2. IStoreRepository.GetAllAsync() で店舗名を取得
        3. EmployeeDto にマッピング（店舗名・雇用形態名・付与基準名を付与）
    → API: JSON返却
  → フロント: 店舗一覧をドロップダウンに設定（登録フォーム用）
  → フロント: 従業員をテーブルに表示
```

---

### 2. 「追加」ボタンをクリック → 従業員が登録される

| 項目 | 内容 |
|------|------|
| 画面の動作 | フォームに入力して「追加」を押すと、新しい従業員が登録される |
| フロント | `EmployeesPage.tsx` → `submit()` → `api.createEmployee(form)` |
| API | `POST /api/employees` |
| コントローラー | `EmployeesController.cs` → `Create()` |
| UseCase | `Application/UseCases/Employees/CreateEmployeeUseCase.cs` |
| ドメイン | `Domain/Employee/Employee.cs` → `Employee.Create()` |
| リポジトリ | `EmployeeRepository.cs` → `AddAsync()` |

**処理の流れ:**
```
「追加」ボタンクリック
  → フロント: api.createEmployee({ name, employeeNumber, storeId, position, employmentType, email, hireDate, grantBasis:0, hoursPerDay:8 })
    → API: POST /api/employees
      → UseCase: CreateEmployeeUseCase.ExecuteAsync(dto)
        1. IStoreRepository.GetByIdAsync(dto.StoreId)
           → 店舗が存在しなければ KeyNotFoundException（404）
        2. Employee.Create(name, employeeNumber, storeId, position, employmentType, email, hireDate, grantBasis, hoursPerDay, now)
           → バリデーション: 従業員名は必須、社員番号は必須、所属店舗は1以上、所定労働時間は0超
        3. Repository.AddAsync(employee) で永続化
      → UseCase: EmployeeDto を返却（店舗名付き）
    → API: 201 Created
  → フロント: 氏名・社員番号・役職・メールをクリア（店舗・雇用形態は維持）
  → フロント: api.getEmployees() で一覧を再読み込み
```

**エラー時:**
```
  → 店舗が存在しない → 404「店舗ID X が見つかりません。」
  → 従業員名が空 → 400「従業員名は必須です。」
  → 社員番号が重複 → DBエラー
  → フロント: 赤文字でエラーメッセージを表示
```

---

### 3. 従業員情報の更新（※画面UI未実装）

| 項目 | 内容 |
|------|------|
| API | `PUT /api/employees/{id}` |
| UseCase | `Application/UseCases/Employees/UpdateEmployeeUseCase.cs` |
| ドメイン | `Employee.cs` → `Employee.Update()` → 従業員名の必須チェック |

---

## テーブル定義

```sql
CREATE TABLE employees (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    employee_number VARCHAR(50) NOT NULL UNIQUE,
    store_id INTEGER NOT NULL REFERENCES stores(id),
    position VARCHAR(100) NOT NULL DEFAULT '',
    employment_type INTEGER NOT NULL DEFAULT 0,
    email VARCHAR(200) NOT NULL DEFAULT '',
    hire_date TIMESTAMP NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    grant_basis INTEGER NOT NULL DEFAULT 0,
    hours_per_day DECIMAL(4,2) NOT NULL DEFAULT 8.00,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/EmployeesPage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getEmployees()`, `createEmployee()` |
| コントローラー | `backend/DailyReport.Api/Controllers/EmployeesController.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Employees/GetEmployeesUseCase.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Employees/CreateEmployeeUseCase.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Employees/UpdateEmployeeUseCase.cs` |
| DTO | `backend/DailyReport.Application/Dtos/EmployeeDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/Employee/Employee.cs` |
| 列挙型 | `backend/DailyReport.Domain/Employee/EmploymentType.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/Employee/IEmployeeRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/EmployeeRepository.cs` |

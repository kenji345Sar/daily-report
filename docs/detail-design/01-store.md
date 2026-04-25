# 店舗マスタ 詳細設計

## 画面の機能と対応するプログラム

### 1. 画面を開いた時 → 店舗一覧が表示される

| 項目 | 内容 |
|------|------|
| 画面の動作 | 登録済みの全店舗がテーブルに一覧表示される |
| フロント | `frontend/src/pages/StoresPage.tsx` の `useEffect` → `api.getStores()` |
| API | `GET /api/stores` |
| コントローラー | `Api/Controllers/StoresController.cs` → `GetAll()` |
| UseCase | `Application/UseCases/Stores/StoreUseCases.cs` → `GetStoresUseCase` |
| リポジトリ | `Infrastructure/Repositories/StoreRepository.cs` → `GetAllAsync()` |
| テーブル | `stores` |

**処理の流れ:**
```
画面表示
  → フロント: api.getStores()
    → API: GET /api/stores
      → UseCase: GetStoresUseCase.ExecuteAsync()
        → Repository: IStoreRepository.GetAllAsync()
          → SQL: SELECT ... FROM stores ORDER BY code
      → UseCase: StoreDto にマッピング
    → API: JSON返却
  → フロント: テーブルに表示（状態は緑「有効」/グレー「無効」バッジ）
```

---

### 2. 「追加」ボタンをクリック → 店舗が登録される

| 項目 | 内容 |
|------|------|
| 画面の動作 | フォームに入力して「追加」を押すと、新しい店舗が登録される |
| フロント | `StoresPage.tsx` → `submit()` → `api.createStore({ name, code, address, phone })` |
| API | `POST /api/stores` |
| コントローラー | `StoresController.cs` → `Create()` |
| UseCase | `StoreUseCases.cs` → `CreateStoreUseCase` |
| ドメイン | `Domain/Store/Store.cs` → `Store.Create()` |
| リポジトリ | `StoreRepository.cs` → `AddAsync()` |

**処理の流れ:**
```
「追加」ボタンクリック
  → フロント: api.createStore({ name, code, address, phone })
    → API: POST /api/stores
      → UseCase: CreateStoreUseCase.ExecuteAsync(dto)
        1. Store.Create(name, code, address, phone, now)
           → バリデーション: 店舗名は必須、コードは必須
        2. Repository.AddAsync(store) で永続化
      → UseCase: StoreDto を返却
    → API: 201 Created
  → フロント: フォーム全項目をクリア
  → フロント: api.getStores() で一覧を再読み込み
```

**エラー時:**
```
  → API: 400 Bad Request（店舗名が空 → 「店舗名は必須です。」）
  → フロント: 赤文字でエラーメッセージを表示
```

---

### 3. 店舗情報の更新（※画面UI未実装）

| 項目 | 内容 |
|------|------|
| API | `PUT /api/stores/{id}` |
| UseCase | `StoreUseCases.cs` → `UpdateStoreUseCase` |
| ドメイン | `Store.cs` → `Store.Update()` → 店舗名の必須チェック |

---

## テーブル定義

```sql
CREATE TABLE stores (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    code VARCHAR(20) NOT NULL UNIQUE,
    address VARCHAR(200) NOT NULL DEFAULT '',
    phone VARCHAR(20) NOT NULL DEFAULT '',
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);
```

## 関連ファイル一覧

| レイヤー | ファイルパス |
|---------|------------|
| フロント | `frontend/src/pages/StoresPage.tsx` |
| API Client | `frontend/src/api/client.ts` → `getStores()`, `createStore()` |
| コントローラー | `backend/DailyReport.Api/Controllers/StoresController.cs` |
| UseCase | `backend/DailyReport.Application/UseCases/Stores/StoreUseCases.cs` |
| DTO | `backend/DailyReport.Application/Dtos/StoreDto.cs` |
| ドメインエンティティ | `backend/DailyReport.Domain/Store/Store.cs` |
| リポジトリI/F | `backend/DailyReport.Domain/Store/IStoreRepository.cs` |
| リポジトリ実装 | `backend/DailyReport.Infrastructure/Repositories/StoreRepository.cs` |

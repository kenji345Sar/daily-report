# API一覧

ベースURL: `http://localhost:5142/api`

## マスタ系

| メソッド | パス | UseCase | 説明 |
|---------|------|---------|------|
| GET | `/stores` | GetStoresUseCase | 店舗一覧 |
| POST | `/stores` | CreateStoreUseCase | 店舗登録 |
| PUT | `/stores/{id}` | UpdateStoreUseCase | 店舗更新 |
| GET | `/employees` | GetEmployeesUseCase | 従業員一覧 |
| GET | `/employees?storeId={id}` | GetEmployeesUseCase | 店舗別従業員 |
| POST | `/employees` | CreateEmployeeUseCase | 従業員登録 |
| PUT | `/employees/{id}` | UpdateEmployeeUseCase | 従業員更新 |
| GET | `/shift-patterns` | GetShiftPatternsUseCase | シフトパターン一覧 |
| POST | `/shift-patterns` | CreateShiftPatternUseCase | シフトパターン登録 |
| PUT | `/shift-patterns/{id}` | UpdateShiftPatternUseCase | シフトパターン更新 |
| GET | `/holidays?year={y}` | GetHolidaysUseCase | 年間祝日一覧 |
| POST | `/holidays` | CreateHolidayUseCase | 祝日登録 |
| DELETE | `/holidays/{id}` | DeleteHolidayUseCase | 祝日削除 |

## シフト系

| メソッド | パス | UseCase | 説明 |
|---------|------|---------|------|
| GET | `/shifts/monthly?storeId&year&month` | GetMonthlyShiftTableUseCase | 月間シフト表 |
| POST | `/shifts` | UpsertShiftUseCase | シフト登録（Upsert） |
| POST | `/shifts/bulk` | BulkUpsertShiftUseCase | シフト一括登録 |

## 勤怠系

| メソッド | パス | UseCase | 説明 |
|---------|------|---------|------|
| GET | `/attendances?employeeId&year&month` | GetAttendancesUseCase | 月次勤怠一覧 |
| GET | `/attendances/summary?employeeId&year&month` | GetMonthlyAttendanceSummaryUseCase | 月次勤怠サマリー |
| POST | `/attendances` | CreateAttendanceUseCase | 日報登録 |
| PUT | `/attendances/{id}` | UpdateAttendanceUseCase | 日報修正 |

## 有給休暇系

| メソッド | パス | UseCase | 説明 |
|---------|------|---------|------|
| GET | `/annual-leaves?employeeId` | GetAnnualLeavesUseCase | 有給一覧 |
| GET | `/annual-leaves/monthly?employeeId&year&month` | GetMonthlyLeaveDaysUseCase | 月別取得日数 |
| GET | `/annual-leaves/overview?employeeId&year&month` | GetEmployeeLeaveOverviewUseCase | 有給概要一括 |
| POST | `/annual-leaves` | CreateAnnualLeaveUseCase | 有給申請 |
| POST | `/annual-leaves/{id}/approve` | ApproveAnnualLeaveUseCase | 承認 |
| POST | `/annual-leaves/{id}/reject` | RejectAnnualLeaveUseCase | 却下 |
| POST | `/annual-leaves/{id}/cancel` | CancelAnnualLeaveUseCase | 取消 |
| GET | `/leave-grants?employeeId&asOf` | GetLeaveGrantsUseCase | 付与履歴・予定 |
| POST | `/leave-grants/execute?employeeId&asOf` | GrantLeaveUseCase | 法定付与実行 |
| GET | `/leave-balance?employeeId` | GetLeaveBalanceUseCase | 有給残数 |

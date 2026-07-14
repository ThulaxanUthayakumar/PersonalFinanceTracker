# Entity Relationship Diagram

```mermaid
erDiagram
  AspNetUsers ||--o{ RefreshTokens : owns
  AspNetUsers ||--|| UserPreferences : has
  AspNetUsers ||--o{ Categories : creates
  AspNetUsers ||--o{ Transactions : owns
  AspNetUsers ||--o{ Budgets : owns
  AspNetUsers ||--o{ SavingsGoals : owns
  AspNetUsers ||--o{ Notifications : receives
  AspNetUsers ||--o{ AuditLogs : produces
  Categories ||--o{ Transactions : classifies
  Categories ||--o{ Budgets : scopes
  Budgets ||--o{ BudgetAlertRecords : emits
  SavingsGoals ||--o{ SavingsContributions : contains

  Categories {
    uniqueidentifier Id PK
    nvarchar UserId FK_nullable
    nvarchar Name
    int Type
    bit IsSystem
    bit IsActive
  }
  Transactions {
    uniqueidentifier Id PK
    nvarchar UserId FK
    uniqueidentifier CategoryId FK
    int Type
    decimal Amount
    char Currency
    datetimeoffset TransactionDateUtc
    bit IsDeleted
  }
  Budgets {
    uniqueidentifier Id PK
    nvarchar UserId FK
    uniqueidentifier CategoryId FK_nullable
    decimal LimitAmount
    datetimeoffset StartDateUtc
    datetimeoffset EndDateUtc
  }
  SavingsGoals {
    uniqueidentifier Id PK
    nvarchar UserId FK
    decimal TargetAmount
    int Status
  }
  SavingsContributions {
    uniqueidentifier Id PK
    uniqueidentifier SavingsGoalId FK
    nvarchar UserId FK
    decimal Amount
    datetimeoffset ContributionDateUtc
  }
```

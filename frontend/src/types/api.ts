export type TransactionType = 1 | 2;
export type BudgetPeriodType = 1 | 2 | 3;
export type GoalStatus = 1 | 2 | 3;

export interface UserSummary { id: string; email: string; displayName: string; profileImageUrl?: string; roles: string[]; emailConfirmed: boolean; isActive: boolean; }
export interface AuthResponse { accessToken: string; expiresAtUtc: string; user: UserSummary; }
export interface Category { id: string; name: string; type: TransactionType; icon?: string; color?: string; isSystem: boolean; isActive: boolean; }
export interface Transaction { id: string; categoryId: string; categoryName: string; type: TransactionType; amount: number; currency: string; transactionDateUtc: string; description: string; paymentMethod: string; notes?: string; receiptPath?: string; receiptOriginalName?: string; receiptContentType?: string; createdAtUtc: string; updatedAtUtc: string; }
export interface PagedResult<T> { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number; }
export interface Budget { id: string; name: string; categoryId?: string; categoryName?: string; periodType: BudgetPeriodType; startDateUtc: string; endDateUtc: string; limitAmount: number; usedAmount: number; remainingAmount: number; progressPercent: number; currency: string; isActive: boolean; alertThresholds: number[]; }
export interface Contribution { id: string; amount: number; contributionDateUtc: string; notes?: string; createdAtUtc: string; }
export interface SavingsGoal { id: string; name: string; description?: string; targetAmount: number; savedAmount: number; remainingAmount: number; progressPercent: number; currency: string; targetDateUtc?: string; status: GoalStatus; icon?: string; contributions: Contribution[]; }
export interface MetricPoint { label: string; income: number; expenses: number; balance: number; }
export interface CategoryAmount { categoryId: string; categoryName: string; amount: number; }
export interface Dashboard { totalIncome: number; totalExpenses: number; totalSavings: number; currentBalance: number; monthlyIncome: number; monthlyExpenses: number; savingsRate: number; unreadNotifications: number; topExpenseCategories: CategoryAmount[]; budgets: Budget[]; goals: SavingsGoal[]; recentTransactions: Transaction[]; monthlyTrend: MetricPoint[]; }
export interface Report { fromUtc: string; toUtc: string; totalIncome: number; totalExpenses: number; netSavings: number; savingsRate: number; averageDailySpending: number; trend: MetricPoint[]; expenseByCategory: CategoryAmount[]; largestTransactions: Transaction[]; }
export interface NotificationItem { id: string; type: number; title: string; message: string; isRead: boolean; actionUrl?: string; createdAtUtc: string; }
export interface Profile { id: string; email: string; displayName: string; profileImageUrl?: string; currency: string; language: string; theme: 'light' | 'dark' | 'system'; budgetAlertsEnabled: boolean; goalAlertsEnabled: boolean; monthlyReminderEnabled: boolean; }

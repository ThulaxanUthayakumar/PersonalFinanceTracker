import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router-dom';
import { LoadingState } from '@/components/common/Feedback';
import { ProtectedRoute } from '@/components/common/ProtectedRoute';
import { AppShell } from '@/layouts/AppShell';

const AdminPage = lazy(() => import('@/pages/AdminPage').then((module) => ({ default: module.AdminPage })));
const BudgetsPage = lazy(() => import('@/pages/BudgetsPage').then((module) => ({ default: module.BudgetsPage })));
const CategoriesPage = lazy(() => import('@/pages/CategoriesPage').then((module) => ({ default: module.CategoriesPage })));
const DashboardPage = lazy(() => import('@/pages/DashboardPage').then((module) => ({ default: module.DashboardPage })));
const GoalsPage = lazy(() => import('@/pages/GoalsPage').then((module) => ({ default: module.GoalsPage })));
const NotFoundPage = lazy(() => import('@/pages/NotFoundPage').then((module) => ({ default: module.NotFoundPage })));
const NotificationsPage = lazy(() => import('@/pages/NotificationsPage').then((module) => ({ default: module.NotificationsPage })));
const ProfilePage = lazy(() => import('@/pages/ProfilePage').then((module) => ({ default: module.ProfilePage })));
const ReportsPage = lazy(() => import('@/pages/ReportsPage').then((module) => ({ default: module.ReportsPage })));
const TransactionsPage = lazy(() => import('@/pages/TransactionsPage').then((module) => ({ default: module.TransactionsPage })));
const AuthLayout = lazy(() => import('@/pages/auth/AuthLayout').then((module) => ({ default: module.AuthLayout })));
const LoginPage = lazy(() => import('@/pages/auth/LoginPage').then((module) => ({ default: module.LoginPage })));
const RegisterPage = lazy(() => import('@/pages/auth/RegisterPage').then((module) => ({ default: module.RegisterPage })));
const ForgotPasswordPage = lazy(() => import('@/pages/auth/PasswordPages').then((module) => ({ default: module.ForgotPasswordPage })));
const ResetPasswordPage = lazy(() => import('@/pages/auth/PasswordPages').then((module) => ({ default: module.ResetPasswordPage })));
const VerifyEmailPage = lazy(() => import('@/pages/auth/PasswordPages').then((module) => ({ default: module.VerifyEmailPage })));

export default function App() {
  return <Suspense fallback={<LoadingState label="Loading page…" />}><Routes><Route element={<AuthLayout />}><Route path="/login" element={<LoginPage />} /><Route path="/register" element={<RegisterPage />} /><Route path="/forgot-password" element={<ForgotPasswordPage />} /><Route path="/reset-password" element={<ResetPasswordPage />} /><Route path="/verify-email" element={<VerifyEmailPage />} /></Route><Route element={<ProtectedRoute />}><Route element={<AppShell />}><Route index element={<DashboardPage />} /><Route path="transactions" element={<TransactionsPage />} /><Route path="categories" element={<CategoriesPage />} /><Route path="budgets" element={<BudgetsPage />} /><Route path="goals" element={<GoalsPage />} /><Route path="reports" element={<ReportsPage />} /><Route path="notifications" element={<NotificationsPage />} /><Route path="profile" element={<ProfilePage />} /><Route element={<ProtectedRoute admin />}><Route path="admin" element={<AdminPage />} /></Route></Route></Route><Route path="/404" element={<NotFoundPage />} /><Route path="*" element={<Navigate to="/404" replace />} /></Routes></Suspense>;
}

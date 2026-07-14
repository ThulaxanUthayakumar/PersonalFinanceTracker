import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useAuth } from '@/contexts/AuthContext';
import { LoadingState } from './Feedback';
export function ProtectedRoute({ admin = false }: { admin?: boolean }) { const { user, loading } = useAuth(); const location = useLocation(); if (loading) return <LoadingState label="Restoring session…" />; if (!user) return <Navigate to="/login" replace state={{ from: location }} />; if (admin && !user.roles.includes('Admin')) return <Navigate to="/" replace />; return <Outlet />; }

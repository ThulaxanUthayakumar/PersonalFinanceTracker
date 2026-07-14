import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { z } from 'zod';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useAuth } from '@/contexts/AuthContext';
import { problemMessage } from '@/lib/utils';
const schema = z.object({ email: z.string().email(), password: z.string().min(1, 'Password is required.') });
type Form = z.infer<typeof schema>;
export function LoginPage() { const { login } = useAuth(); const navigate = useNavigate(); const location = useLocation(); const [error, setError] = useState(''); const { register, handleSubmit, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(schema) }); const submit = handleSubmit(async (values) => { try { setError(''); await login(values.email, values.password); const from = (location.state as { from?: { pathname?: string } } | null)?.from?.pathname ?? '/'; navigate(from, { replace: true }); } catch (e) { setError(problemMessage(e)); } }); return <div><h1 className="text-3xl font-bold">Welcome back</h1><p className="mt-2 text-muted-foreground">Sign in to your finance workspace.</p>{error && <div className="mt-5 rounded-lg bg-destructive/10 p-3 text-sm text-destructive">{error}</div>}<form className="mt-6 space-y-4" onSubmit={submit}><label className="grid gap-2 text-sm font-medium">Email<Input type="email" autoComplete="email" {...register('email')} />{errors.email && <span className="text-xs text-destructive">{errors.email.message}</span>}</label><label className="grid gap-2 text-sm font-medium">Password<Input type="password" autoComplete="current-password" {...register('password')} />{errors.password && <span className="text-xs text-destructive">{errors.password.message}</span>}</label><div className="text-right"><Link className="text-sm text-primary hover:underline" to="/forgot-password">Forgot password?</Link></div><Button className="w-full" size="lg" disabled={isSubmitting}>{isSubmitting ? 'Signing in…' : 'Sign in'}</Button></form><p className="mt-6 text-center text-sm text-muted-foreground">No account? <Link className="font-medium text-primary hover:underline" to="/register">Create one</Link></p></div>; }

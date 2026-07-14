import { AnimatePresence, motion } from 'framer-motion';
import { BarChart3, Bell, Goal, LayoutDashboard, ListTree, LogOut, Menu, Moon, PiggyBank, ReceiptText, Settings, Shield, Sun, X } from 'lucide-react';
import { useState } from 'react';
import { NavLink, Outlet } from 'react-router-dom';
import { Button } from '@/components/ui/button';
import { useAuth } from '@/contexts/AuthContext';
import { useTheme } from '@/contexts/ThemeContext';
import { cn } from '@/lib/utils';

const links = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard }, { to: '/transactions', label: 'Transactions', icon: ReceiptText },
  { to: '/categories', label: 'Categories', icon: ListTree },
  { to: '/budgets', label: 'Budgets', icon: PiggyBank }, { to: '/goals', label: 'Savings Goals', icon: Goal },
  { to: '/reports', label: 'Reports', icon: BarChart3 }, { to: '/notifications', label: 'Notifications', icon: Bell },
  { to: '/profile', label: 'Profile', icon: Settings },
];

export function AppShell() {
  const [open, setOpen] = useState(false); const { user, logout } = useAuth(); const { theme, setTheme } = useTheme();
  const nav = <><div className="mb-7 flex items-center gap-3 px-2"><div className="grid h-10 w-10 place-items-center rounded-xl bg-primary text-primary-foreground"><PiggyBank /></div><div><div className="font-bold">FinanceFlow</div><div className="text-xs text-muted-foreground">Money, clearly.</div></div></div><nav className="space-y-1">{links.map(({ to, label, icon: Icon }) => <NavLink key={to} to={to} end={to === '/'} onClick={() => setOpen(false)} className={({ isActive }) => cn('flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition', isActive ? 'bg-primary text-primary-foreground shadow' : 'text-muted-foreground hover:bg-muted hover:text-foreground')}><Icon className="h-4 w-4" />{label}</NavLink>)}{user?.roles.includes('Admin') && <NavLink to="/admin" onClick={() => setOpen(false)} className={({ isActive }) => cn('flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium', isActive ? 'bg-primary text-primary-foreground' : 'text-muted-foreground hover:bg-muted')}><Shield className="h-4 w-4" />Admin</NavLink>}</nav></>;
  return <div className="min-h-screen"><aside className="fixed inset-y-0 left-0 z-30 hidden w-64 border-r bg-card/80 p-5 backdrop-blur-xl lg:block">{nav}</aside><AnimatePresence>{open && <><motion.div initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }} className="fixed inset-0 z-40 bg-black/50 lg:hidden" onClick={() => setOpen(false)} /><motion.aside initial={{ x: -280 }} animate={{ x: 0 }} exit={{ x: -280 }} className="fixed inset-y-0 left-0 z-50 w-72 bg-background p-5 lg:hidden"><Button variant="ghost" className="absolute right-3 top-3" onClick={() => setOpen(false)}><X /></Button>{nav}</motion.aside></>}</AnimatePresence><header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b bg-background/80 px-4 backdrop-blur-xl lg:ml-64 lg:px-8"><Button variant="ghost" className="lg:hidden" onClick={() => setOpen(true)}><Menu /></Button><div className="ml-auto flex items-center gap-2"><Button variant="ghost" aria-label="Toggle theme" onClick={() => setTheme(theme === 'dark' ? 'light' : 'dark')}>{theme === 'dark' ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}</Button><div className="hidden text-right sm:block"><div className="text-sm font-medium">{user?.displayName}</div><div className="text-xs text-muted-foreground">{user?.email}</div></div><Button variant="outline" size="sm" onClick={() => void logout()}><LogOut className="h-4 w-4" /><span className="hidden sm:inline">Logout</span></Button></div></header><main className="p-4 lg:ml-64 lg:p-8"><Outlet /></main></div>;
}

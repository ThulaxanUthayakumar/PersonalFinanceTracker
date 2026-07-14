import { forwardRef, type ButtonHTMLAttributes } from 'react';
import { cn } from '@/lib/utils';

type Props = ButtonHTMLAttributes<HTMLButtonElement> & { variant?: 'default' | 'secondary' | 'outline' | 'destructive' | 'ghost'; size?: 'sm' | 'md' | 'lg' };
export const Button = forwardRef<HTMLButtonElement, Props>(({ className, variant = 'default', size = 'md', ...props }, ref) => (
  <button ref={ref} className={cn('inline-flex items-center justify-center gap-2 rounded-lg font-medium transition disabled:pointer-events-none disabled:opacity-50',
    variant === 'default' && 'bg-primary text-primary-foreground hover:opacity-90', variant === 'secondary' && 'bg-secondary text-secondary-foreground hover:bg-secondary/80',
    variant === 'outline' && 'border bg-background hover:bg-muted', variant === 'destructive' && 'bg-destructive text-destructive-foreground hover:opacity-90',
    variant === 'ghost' && 'hover:bg-muted', size === 'sm' && 'h-8 px-3 text-sm', size === 'md' && 'h-10 px-4', size === 'lg' && 'h-12 px-6', className)} {...props} />
));
Button.displayName = 'Button';

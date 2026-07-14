import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

export function cn(...inputs: ClassValue[]): string { return twMerge(clsx(inputs)); }
export function formatCurrency(value: number, currency = 'USD'): string {
  return new Intl.NumberFormat(undefined, { style: 'currency', currency }).format(value);
}
export function toDateInput(value?: string): string { return value ? value.slice(0, 10) : new Date().toISOString().slice(0, 10); }
export function problemMessage(error: unknown): string {
  if (typeof error === 'object' && error !== null && 'response' in error) {
    const response = (error as { response?: { data?: { detail?: string; message?: string; title?: string } } }).response;
    return response?.data?.detail ?? response?.data?.message ?? response?.data?.title ?? 'Request failed.';
  }
  return error instanceof Error ? error.message : 'Request failed.';
}

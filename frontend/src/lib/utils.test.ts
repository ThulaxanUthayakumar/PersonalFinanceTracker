import { describe, expect, it } from 'vitest';
import { formatCurrency, toDateInput } from './utils';
describe('format helpers', () => { it('formats currency', () => expect(formatCurrency(12.5, 'USD')).toContain('12.50')); it('returns a date input value', () => expect(toDateInput('2026-07-14T00:00:00Z')).toBe('2026-07-14')); });

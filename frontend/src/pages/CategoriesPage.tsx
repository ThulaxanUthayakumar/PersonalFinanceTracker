import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { api } from '@/api/client';
import { EmptyState, ErrorState, LoadingState } from '@/components/common/Feedback';
import { Modal } from '@/components/common/Modal';
import { PageHeader } from '@/components/common/PageHeader';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input, Select } from '@/components/ui/input';
import { problemMessage } from '@/lib/utils';
import type { Category } from '@/types/api';

const schema = z.object({
  name: z.string().min(1).max(100),
  type: z.coerce.number().refine((value) => value === 1 || value === 2),
  icon: z.string().max(50).optional(),
  color: z.string().max(30).optional(),
});
type Form = z.infer<typeof schema>;

export function CategoriesPage() {
  const client = useQueryClient();
  const [open, setOpen] = useState(false);
  const [error, setError] = useState('');
  const query = useQuery({ queryKey: ['categories'], queryFn: async () => (await api.get<Category[]>('/categories')).data });
  const form = useForm<Form>({ resolver: zodResolver(schema), defaultValues: { name: '', type: 2, icon: '', color: '' } });
  const create = useMutation({
    mutationFn: (values: Form) => api.post('/categories', { ...values, type: Number(values.type) }),
    onSuccess: async () => { setOpen(false); form.reset(); await client.invalidateQueries({ queryKey: ['categories'] }); },
    onError: (value) => setError(problemMessage(value)),
  });
  const remove = useMutation({ mutationFn: (id: string) => api.delete(`/categories/${id}`), onSuccess: () => client.invalidateQueries({ queryKey: ['categories'] }) });

  return <div className="page-grid"><PageHeader title="Categories" description="Use protected defaults or create categories that match your life." actions={<Button onClick={() => setOpen(true)}><Plus className="h-4 w-4" />New category</Button>} />{query.isLoading ? <LoadingState /> : query.isError ? <ErrorState message={problemMessage(query.error)} /> : query.data!.length === 0 ? <Card><EmptyState title="No categories" description="Create a custom income or expense category." /></Card> : <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">{query.data!.map((category) => <Card key={category.id}><CardContent className="flex items-center gap-4 pt-5"><div className="grid h-11 w-11 place-items-center rounded-xl bg-primary/10 text-xl">{category.icon || (category.type === 1 ? '↗' : '↘')}</div><div className="min-w-0 flex-1"><h2 className="font-semibold">{category.name}</h2><p className="text-xs text-muted-foreground">{category.type === 1 ? 'Income' : 'Expense'} · {category.isSystem ? 'System' : 'Custom'}</p></div>{!category.isSystem && <Button variant="ghost" size="sm" onClick={() => { if (confirm('Delete this category? Categories in use will be deactivated.')) remove.mutate(category.id); }}><Trash2 className="h-4 w-4" /></Button>}</CardContent></Card>)}</section>}<Modal open={open} onOpenChange={setOpen} title="Create category"><form className="space-y-4" onSubmit={form.handleSubmit((values) => { setError(''); create.mutate(values); })}>{error && <div className="rounded-lg bg-destructive/10 p-3 text-sm text-destructive">{error}</div>}<label className="grid gap-2 text-sm">Name<Input {...form.register('name')} /></label><label className="grid gap-2 text-sm">Type<Select {...form.register('type')}><option value="1">Income</option><option value="2">Expense</option></Select></label><div className="grid grid-cols-2 gap-3"><label className="grid gap-2 text-sm">Icon<Input placeholder="Optional emoji" {...form.register('icon')} /></label><label className="grid gap-2 text-sm">Color token<Input placeholder="Optional" {...form.register('color')} /></label></div><Button className="w-full" disabled={create.isPending}>Create category</Button></form></Modal></div>;
}

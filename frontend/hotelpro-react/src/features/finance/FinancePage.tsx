import React, { useState } from 'react';
import { Box, Button, Card, CardContent, Dialog, DialogActions, DialogContent, DialogTitle, Grid, MenuItem, TextField, Typography } from '@mui/material';
import { CheckCircle, Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import dayjs from 'dayjs';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const FinancePage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ expenseCategoryId: 1, title: '', amount: 0, expenseDate: dayjs().format('YYYY-MM-DD'), description: '' });

  const { data: summary } = useQuery({
    queryKey: ['finance-summary'],
    queryFn: async () => (await apiClient.get('/finance/summary')).data,
  });

  const { data: categories = [] } = useQuery<any[]>({
    queryKey: ['expense-categories'],
    queryFn: async () => (await apiClient.get('/finance/expense-categories')).data,
  });

  const { data: expensesData, isLoading } = useQuery({
    queryKey: ['expenses', page],
    queryFn: async () => (await apiClient.get('/finance/expenses', { params: { pageNumber: page, pageSize: 20 } })).data,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/finance/expenses', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['expenses'] });
      qc.invalidateQueries({ queryKey: ['finance-summary'] });
      setOpen(false);
    },
  });

  const approveMutation = useMutation({
    mutationFn: async (id: number) => apiClient.post(`/finance/expenses/${id}/approve`),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['expenses'] }),
  });

  const columns: ColumnDef<any>[] = [
    { key: 'date', header: t('common.date'), render: (e) => e.expenseDate },
    { key: 'cat', header: 'Category', render: (e) => e.categoryName },
    { key: 'title', header: 'Title', render: (e) => e.title },
    { key: 'amt', header: 'Amount', render: (e) => `$${e.amount.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (e) => <StatusBadge status={e.isApproved ? 'Approved' : 'Pending'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (e) =>
        !e.isApproved ? (
          <Button size="small" color="success" startIcon={<CheckCircle size={14} />} onClick={() => approveMutation.mutate(e.id)}>
            {t('common.approve')}
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.finance')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpen(true)}>
            {t('common.create')}
          </Button>
        }
      />

      {summary && (
        <Grid container spacing={2} sx={{ mb: 3 }}>
          {[
            { label: t('dashboard.totalRevenue'), val: summary.totalRevenue },
            { label: t('dashboard.totalExpenses'), val: summary.totalExpenses },
            { label: t('dashboard.netRevenue'), val: summary.netRevenue },
            { label: 'Pending Receivables', val: summary.pendingReceivables },
          ].map((c, idx) => (
            <Grid size={{ xs: 12, sm: 6, md: 3 }} key={idx}>
              <Card>
                <CardContent>
                  <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>
                    {c.label}
                  </Typography>
                  <Typography variant="h5" color="primary.main" sx={{ fontWeight: 800, mt: 0.5 }}>
                    ${Number(c.val).toFixed(2)}
                  </Typography>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}

      <DataTable
        columns={columns}
        rows={expensesData?.items ?? []}
        totalCount={expensesData?.totalCount ?? 0}
        pageNumber={page}
        pageSize={20}
        onPageChange={setPage}
        loading={isLoading}
        getRowKey={(e) => e.id}
      />

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField select label="Category" value={form.expenseCategoryId} onChange={(e) => setForm({ ...form, expenseCategoryId: Number(e.target.value) })}>
            {categories.map((c) => (
              <MenuItem key={c.id} value={c.id}>
                {c.name}
              </MenuItem>
            ))}
          </TextField>
          <TextField label="Title" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} />
          <TextField type="number" label="Amount" value={form.amount} onChange={(e) => setForm({ ...form, amount: Number(e.target.value) })} />
          <TextField type="date" label={t('common.date')} value={form.expenseDate} onChange={(e) => setForm({ ...form, expenseDate: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
          <TextField label="Description" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createMutation.mutate()}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

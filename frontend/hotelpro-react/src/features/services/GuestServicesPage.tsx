import React, { useState } from 'react';
import { Box, Button, Card, CardContent, Grid, Typography, Dialog, DialogTitle, DialogContent, DialogActions, TextField, MenuItem } from '@mui/material';
import { Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const GuestServicesPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ guestServiceId: 1, reservationId: 1, quantity: 1, addToInvoice: true, notes: '' });

  const { data: catalog = [] } = useQuery<any[]>({
    queryKey: ['guest-services-catalog'],
    queryFn: async () => (await apiClient.get('/guest-services/catalog')).data,
  });

  const { data: requestsData, isLoading } = useQuery({
    queryKey: ['guest-service-requests', page],
    queryFn: async () => (await apiClient.get('/guest-services/requests', { params: { pageNumber: page, pageSize: 20 } })).data,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/guest-services/requests', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['guest-service-requests'] });
      setOpen(false);
    },
  });

  const completeMutation = useMutation({
    mutationFn: async (id: number) => apiClient.patch(`/guest-services/requests/${id}`, { status: 4 }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['guest-service-requests'] }),
  });

  const columns: ColumnDef<any>[] = [
    { key: 'svc', header: 'Service', render: (r) => r.serviceName },
    { key: 'res', header: t('reservations.reservationNumber'), render: (r) => r.reservationNumber },
    { key: 'qty', header: 'Qty', render: (r) => r.quantity },
    { key: 'total', header: t('common.total'), render: (r) => `$${r.totalPrice.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (r) => <StatusBadge status={r.status === 4 ? 'Completed' : 'Pending'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (r) =>
        r.status !== 4 ? (
          <Button size="small" variant="outlined" onClick={() => completeMutation.mutate(r.id)}>
            Complete
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.guestServices')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpen(true)}>
            {t('common.create')}
          </Button>
        }
      />

      <Grid container spacing={2} sx={{ mb: 3 }}>
        {catalog.map((s) => (
          <Grid size={{ xs: 12, sm: 6, md: 3 }} key={s.id}>
            <Card>
              <CardContent>
                <Typography variant="caption" color="secondary.dark" sx={{ fontWeight: 700 }}>
                  {s.category}
                </Typography>
                <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                  {s.name}
                </Typography>
                <Typography variant="h6" color="primary.main" sx={{ fontWeight: 800 }}>
                  ${s.price.toFixed(2)}
                </Typography>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>

      <DataTable
        columns={columns}
        rows={requestsData?.items ?? []}
        totalCount={requestsData?.totalCount ?? 0}
        pageNumber={page}
        pageSize={20}
        onPageChange={setPage}
        loading={isLoading}
        getRowKey={(r) => r.id}
      />

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField select label="Service" value={form.guestServiceId} onChange={(e) => setForm({ ...form, guestServiceId: Number(e.target.value) })}>
            {catalog.map((s) => (
              <MenuItem key={s.id} value={s.id}>
                {s.name} (${s.price})
              </MenuItem>
            ))}
          </TextField>
          <TextField type="number" label="Reservation ID" value={form.reservationId} onChange={(e) => setForm({ ...form, reservationId: Number(e.target.value) })} />
          <TextField type="number" label="Quantity" value={form.quantity} onChange={(e) => setForm({ ...form, quantity: Number(e.target.value) })} />
          <TextField label={t('common.notes')} value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} />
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

import React, { useState } from 'react';
import { Box, Button, Chip, Dialog, DialogActions, DialogContent, DialogTitle, Switch, FormControlLabel, TextField } from '@mui/material';
import { Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';

interface GuestDto {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  email: string;
  phone: string;
  nationality?: string;
  nationalIdOrPassport?: string;
  isVip: boolean;
  totalReservations: number;
}

export const GuestsPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ firstName: '', lastName: '', email: '', phone: '', nationality: '', nationalIdOrPassport: '', isVip: false });

  const { data, isLoading } = useQuery({
    queryKey: ['guests', page, search],
    queryFn: async () => (await apiClient.get('/guests', { params: { pageNumber: page, pageSize: 20, search } })).data,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/guests', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['guests'] });
      setOpen(false);
    },
  });

  const columns: ColumnDef<GuestDto>[] = [
    {
      key: 'name',
      header: t('reservations.guest'),
      render: (g) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <span>{g.fullName}</span>
          {g.isVip && <Chip label="VIP" size="small" color="secondary" sx={{ fontWeight: 700 }} />}
        </Box>
      ),
    },
    { key: 'email', header: t('auth.email'), render: (g) => g.email },
    { key: 'phone', header: 'Phone', render: (g) => g.phone },
    { key: 'nat', header: 'Nationality', render: (g) => g.nationality ?? '-' },
    { key: 'id', header: 'ID / Passport', render: (g) => g.nationalIdOrPassport ?? '-' },
    { key: 'res', header: t('nav.reservations'), render: (g) => g.totalReservations },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.guests')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpen(true)}>
            {t('common.create')}
          </Button>
        }
      />

      <DataTable
        columns={columns}
        rows={data?.items ?? []}
        totalCount={data?.totalCount ?? 0}
        pageNumber={page}
        pageSize={20}
        onPageChange={setPage}
        search={search}
        onSearchChange={setSearch}
        loading={isLoading}
        getRowKey={(g) => g.id}
      />

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField label="First Name" value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />
          <TextField label="Last Name" value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />
          <TextField label={t('auth.email')} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          <TextField label="Phone" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} />
          <TextField label="Nationality" value={form.nationality} onChange={(e) => setForm({ ...form, nationality: e.target.value })} />
          <TextField label="National ID / Passport" value={form.nationalIdOrPassport} onChange={(e) => setForm({ ...form, nationalIdOrPassport: e.target.value })} />
          <FormControlLabel control={<Switch checked={form.isVip} onChange={(e) => setForm({ ...form, isVip: e.target.checked })} />} label="VIP Guest" />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createMutation.mutate()} disabled={createMutation.isPending}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

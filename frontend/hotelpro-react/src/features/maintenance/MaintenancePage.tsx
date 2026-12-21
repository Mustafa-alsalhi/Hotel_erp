import React, { useState } from 'react';
import { Box, Button, Checkbox, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, MenuItem, TextField } from '@mui/material';
import { Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const MaintenancePage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ roomId: 1, issueType: 'Electrical', description: '', priority: 2, requiresOutOfService: false });

  const { data, isLoading } = useQuery({
    queryKey: ['maintenance', page],
    queryFn: async () => (await apiClient.get('/maintenance', { params: { pageNumber: page, pageSize: 20 } })).data,
  });

  const { data: roomsData } = useQuery({
    queryKey: ['rooms-select'],
    queryFn: async () => (await apiClient.get('/rooms', { params: { pageSize: 100 } })).data,
    enabled: open,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/maintenance', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['maintenance'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
      setOpen(false);
    },
  });

  const updateMutation = useMutation({
    mutationFn: async ({ id, status }: { id: number; status: number }) => apiClient.patch(`/maintenance/${id}`, { status }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['maintenance'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
    },
  });

  const statusLabel = (s: number) => ({ 1: 'Open', 2: 'Assigned', 3: 'InProgress', 4: 'Resolved', 5: 'Closed' }[s] || 'Open');

  const columns: ColumnDef<any>[] = [
    { key: 'room', header: t('rooms.roomNumber'), render: (r) => r.roomNumber },
    { key: 'issue', header: 'Issue Type', render: (r) => r.issueType },
    { key: 'desc', header: 'Description', render: (r) => r.description },
    { key: 'status', header: t('common.status'), render: (r) => <StatusBadge status={statusLabel(r.status)} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (r) =>
        r.status < 5 ? (
          <Button size="small" variant="contained" color="success" onClick={() => updateMutation.mutate({ id: r.id, status: 5 })}>
            Close
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.maintenance')}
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
        loading={isLoading}
        getRowKey={(r) => r.id}
      />

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField select label={t('rooms.roomNumber')} value={form.roomId} onChange={(e) => setForm({ ...form, roomId: Number(e.target.value) })}>
            {(roomsData?.items ?? []).map((rm: any) => (
              <MenuItem key={rm.id} value={rm.id}>
                {rm.roomNumber}
              </MenuItem>
            ))}
          </TextField>
          <TextField label="Issue Type" value={form.issueType} onChange={(e) => setForm({ ...form, issueType: e.target.value })} />
          <TextField label="Description" multiline rows={2} value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} />
          <FormControlLabel
            control={<Checkbox checked={form.requiresOutOfService} onChange={(e) => setForm({ ...form, requiresOutOfService: e.target.checked })} />}
            label="Mark Room Out of Service"
          />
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

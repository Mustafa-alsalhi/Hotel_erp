import React, { useState } from 'react';
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TextField } from '@mui/material';
import { Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const HousekeepingPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({ roomId: 1, priority: 2, notes: '' });

  const { data, isLoading } = useQuery({
    queryKey: ['housekeeping', page],
    queryFn: async () => (await apiClient.get('/housekeeping', { params: { pageNumber: page, pageSize: 20 } })).data,
  });

  const { data: roomsData } = useQuery({
    queryKey: ['rooms-select'],
    queryFn: async () => (await apiClient.get('/rooms', { params: { pageSize: 100 } })).data,
    enabled: open,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/housekeeping', { ...form, scheduledFor: new Date().toISOString() }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['housekeeping'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
      setOpen(false);
    },
  });

  const updateStatusMutation = useMutation({
    mutationFn: async ({ id, status }: { id: number; status: number }) => apiClient.patch(`/housekeeping/${id}`, { status }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['housekeeping'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
    },
  });

  const statusLabel = (s: number) => ({ 1: 'Pending', 2: 'Assigned', 3: 'InProgress', 4: 'Completed', 5: 'Cancelled' }[s] || 'Pending');

  const columns: ColumnDef<any>[] = [
    { key: 'room', header: t('rooms.roomNumber'), render: (r) => r.roomNumber },
    { key: 'floor', header: t('rooms.floor'), render: (r) => r.floor },
    { key: 'assigned', header: 'Assigned To', render: (r) => r.assignedToName ?? '-' },
    { key: 'status', header: t('common.status'), render: (r) => <StatusBadge status={statusLabel(r.status)} /> },
    { key: 'notes', header: t('common.notes'), render: (r) => r.notes ?? '-' },
    {
      key: 'act',
      header: t('common.actions'),
      render: (r) =>
        r.status < 4 ? (
          <Box sx={{ display: 'flex', gap: 1 }}>
            {r.status !== 3 && (
              <Button size="small" onClick={() => updateStatusMutation.mutate({ id: r.id, status: 3 })}>
                Start
              </Button>
            )}
            <Button size="small" variant="contained" color="success" onClick={() => updateStatusMutation.mutate({ id: r.id, status: 4 })}>
              Complete
            </Button>
          </Box>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.housekeeping')}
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
                {rm.roomNumber} ({rm.roomTypeName})
              </MenuItem>
            ))}
          </TextField>
          <TextField select label="Priority" value={form.priority} onChange={(e) => setForm({ ...form, priority: Number(e.target.value) })}>
            <MenuItem value={1}>Low</MenuItem>
            <MenuItem value={2}>Medium</MenuItem>
            <MenuItem value={3}>High</MenuItem>
            <MenuItem value={4}>Urgent</MenuItem>
          </TextField>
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

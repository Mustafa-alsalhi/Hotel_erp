import React, { useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  TextField,
  Typography,
} from '@mui/material';
import { Plus, XCircle } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import dayjs from 'dayjs';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

interface ReservationDto {
  id: number;
  reservationNumber: string;
  primaryGuestName: string;
  checkInDate: string;
  checkOutDate: string;
  nights: number;
  status: number;
  totalAmount: number;
  rooms: Array<{ roomId: number; roomNumber: string }>;
}

export const ReservationsPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [open, setOpen] = useState(false);
  const [cancelTarget, setCancelTarget] = useState<number | null>(null);
  const [cancelReason, setCancelReason] = useState('');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);

  const [form, setForm] = useState({
    primaryGuestId: 0,
    roomIds: [] as number[],
    checkInDate: dayjs().format('YYYY-MM-DD'),
    checkOutDate: dayjs().add(2, 'day').format('YYYY-MM-DD'),
    adults: 2,
    children: 0,
    ratePlanId: '' as string | number,
    notes: '',
  });

  const { data, isLoading } = useQuery({
    queryKey: ['reservations', page, search],
    queryFn: async () => (await apiClient.get('/reservations', { params: { pageNumber: page, pageSize: 20, search } })).data,
  });

  const { data: guestsData } = useQuery({
    queryKey: ['guests-select'],
    queryFn: async () => (await apiClient.get('/guests', { params: { pageSize: 100 } })).data,
    enabled: open,
  });

  const { data: availableRooms = [] } = useQuery<Array<{ id: number; roomNumber: string; roomTypeName: string; basePrice: number }>>({
    queryKey: ['available-rooms', form.checkInDate, form.checkOutDate],
    queryFn: async () =>
      (await apiClient.get('/rooms/available', { params: { checkIn: form.checkInDate, checkOut: form.checkOutDate } })).data,
    enabled: open && !!form.checkInDate && !!form.checkOutDate,
  });

  const { data: ratePlans = [] } = useQuery<Array<{ id: number; name: string }>>({
    queryKey: ['rate-plans'],
    queryFn: async () => (await apiClient.get('/pricing/rate-plans')).data,
    enabled: open,
  });

  const { data: quote } = useQuery({
    queryKey: ['price-quote', form.roomIds, form.checkInDate, form.checkOutDate, form.ratePlanId],
    queryFn: async () =>
      (
        await apiClient.post('/pricing/quote', {
          roomIds: form.roomIds,
          checkInDate: form.checkInDate,
          checkOutDate: form.checkOutDate,
          ratePlanId: form.ratePlanId ? Number(form.ratePlanId) : null,
        })
      ).data,
    enabled: open && form.roomIds.length > 0,
  });

  const createMutation = useMutation({
    mutationFn: async () =>
      apiClient.post('/reservations', {
        ...form,
        ratePlanId: form.ratePlanId ? Number(form.ratePlanId) : null,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['reservations'] });
      qc.invalidateQueries({ queryKey: ['dashboard-summary'] });
      setOpen(false);
      setErrorMsg(null);
    },
    onError: (err: any) => setErrorMsg(err.response?.data?.detail || t('common.error')),
  });

  const cancelMutation = useMutation({
    mutationFn: async () => apiClient.post(`/reservations/${cancelTarget}/cancel`, { reason: cancelReason }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['reservations'] });
      setCancelTarget(null);
      setCancelReason('');
    },
  });

  const columns: ColumnDef<ReservationDto>[] = [
    { key: 'num', header: t('reservations.reservationNumber'), render: (r) => <Typography sx={{ fontWeight: 700 }}>{r.reservationNumber}</Typography> },
    { key: 'guest', header: t('reservations.guest'), render: (r) => r.primaryGuestName },
    {
      key: 'rooms',
      header: t('nav.rooms'),
      render: (r) => (
        <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
          {r.rooms.map((rm) => (
            <Chip key={rm.roomId} label={rm.roomNumber} size="small" />
          ))}
        </Box>
      ),
    },
    { key: 'dates', header: `${t('reservations.checkIn')} → ${t('reservations.checkOut')}`, render: (r) => `${r.checkInDate} → ${r.checkOutDate} (${r.nights}n)` },
    { key: 'status', header: t('common.status'), render: (r) => <StatusBadge status={r.status} domain="reservation" /> },
    { key: 'total', header: t('common.total'), render: (r) => `$${r.totalAmount.toFixed(2)}` },
    {
      key: 'actions',
      header: t('common.actions'),
      render: (r) =>
        r.status === 1 || r.status === 2 ? (
          <Button size="small" color="error" startIcon={<XCircle size={15} />} onClick={() => setCancelTarget(r.id)}>
            {t('common.cancel')}
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('reservations.title')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpen(true)}>
            {t('reservations.newReservation')}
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
        getRowKey={(r) => r.id}
      />

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>{t('reservations.newReservation')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          {errorMsg && <Alert severity="error">{errorMsg}</Alert>}

          <TextField
            select
            label={t('reservations.guest')}
            value={form.primaryGuestId || ''}
            onChange={(e) => setForm({ ...form, primaryGuestId: Number(e.target.value) })}
          >
            {(guestsData?.items ?? []).map((g: any) => (
              <MenuItem key={g.id} value={g.id}>
                {g.fullName} ({g.phone})
              </MenuItem>
            ))}
          </TextField>

          <Box sx={{ display: 'flex', gap: 2 }}>
            <TextField
              fullWidth
              type="date"
              label={t('reservations.checkIn')}
              value={form.checkInDate}
              onChange={(e) => setForm({ ...form, checkInDate: e.target.value, roomIds: [] })}
              slotProps={{ inputLabel: { shrink: true } }}
            />
            <TextField
              fullWidth
              type="date"
              label={t('reservations.checkOut')}
              value={form.checkOutDate}
              onChange={(e) => setForm({ ...form, checkOutDate: e.target.value, roomIds: [] })}
              slotProps={{ inputLabel: { shrink: true } }}
            />
          </Box>

          <TextField
            select
            label={t('nav.rooms')}
            slotProps={{ select: { multiple: true } }}
            value={form.roomIds}
            onChange={(e) => setForm({ ...form, roomIds: e.target.value as unknown as number[] })}
          >
            {availableRooms.map((rm) => (
              <MenuItem key={rm.id} value={rm.id}>
                {rm.roomNumber} - {rm.roomTypeName} (${rm.basePrice}/n)
              </MenuItem>
            ))}
          </TextField>

          <TextField
            select
            label={t('reservations.ratePlan')}
            value={form.ratePlanId}
            onChange={(e) => setForm({ ...form, ratePlanId: e.target.value })}
          >
            <MenuItem value="">Standard</MenuItem>
            {ratePlans.map((rp) => (
              <MenuItem key={rp.id} value={rp.id}>
                {rp.name}
              </MenuItem>
            ))}
          </TextField>

          {quote && (
            <Alert severity="info">
              {t('reservations.nights')}: {quote.nights} | SubTotal: ${quote.subTotal.toFixed(2)} | Discount: -${quote.discountAmount.toFixed(2)} | Tax: ${quote.taxAmount.toFixed(2)} |{' '}
              <strong>
                {t('common.total')}: ${quote.totalAmount.toFixed(2)}
              </strong>
            </Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createMutation.mutate()} disabled={createMutation.isPending || !form.primaryGuestId || form.roomIds.length === 0}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={cancelTarget !== null} onClose={() => setCancelTarget(null)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('reservations.cancelReason')}</DialogTitle>
        <DialogContent sx={{ pt: '12px !important' }}>
          <TextField fullWidth label={t('reservations.cancelReason')} value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCancelTarget(null)}>{t('common.close')}</Button>
          <Button color="error" variant="contained" onClick={() => cancelMutation.mutate()} disabled={!cancelReason.trim()}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

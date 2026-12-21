import React, { useState } from 'react';
import {
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Grid,
  MenuItem,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material';
import { LayoutGrid, Map as MapIcon, Plus, Table as TableIcon } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';
import { useAuthStore } from '../../store/authStore';

interface RoomDto {
  id: number;
  roomNumber: string;
  floor: number;
  roomTypeId: number;
  roomTypeName: string;
  capacity: number;
  basePrice: number;
  status: number;
  description?: string;
  amenities: string[];
}

interface RoomTypeDto {
  id: number;
  name: string;
  basePricePerNight: number;
  maxAdults: number;
}

const STATUS_COLORS: Record<number, string> = {
  1: '#2E7D32',
  2: '#D32F2F',
  3: '#0288D1',
  4: '#ED6C02',
  5: '#7B1FA2',
  6: '#616161',
};

export const RoomsPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const hasPermission = useAuthStore((s) => s.hasPermission);

  const [viewMode, setViewMode] = useState<'table' | 'cards' | 'floor'>('floor');
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const [form, setForm] = useState({ roomNumber: '', floor: 1, roomTypeId: 1, capacity: 2, basePrice: 150, description: '' });

  const { data, isLoading } = useQuery({
    queryKey: ['rooms', page, search],
    queryFn: async () => (await apiClient.get('/rooms', { params: { pageNumber: page, pageSize: 50, search } })).data,
  });

  const { data: roomTypes = [] } = useQuery<RoomTypeDto[]>({
    queryKey: ['room-types'],
    queryFn: async () => (await apiClient.get('/rooms/types')).data,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/rooms', { ...form, amenities: ['Wi-Fi', 'Smart TV'] }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['rooms'] });
      setDialogOpen(false);
    },
  });

  const statusMutation = useMutation({
    mutationFn: async ({ id, status }: { id: number; status: number }) =>
      apiClient.patch(`/rooms/${id}/status`, status, { headers: { 'Content-Type': 'application/json' } }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['rooms'] }),
  });

  const rooms: RoomDto[] = data?.items ?? [];
  const floors = Array.from(new Set(rooms.map((r) => r.floor))).sort((a, b) => a - b);

  const columns: ColumnDef<RoomDto>[] = [
    { key: 'num', header: t('rooms.roomNumber'), render: (r) => <Typography sx={{ fontWeight: 700 }}>{r.roomNumber}</Typography> },
    { key: 'floor', header: t('rooms.floor'), render: (r) => r.floor },
    { key: 'type', header: t('rooms.roomType'), render: (r) => r.roomTypeName },
    { key: 'cap', header: t('rooms.capacity'), render: (r) => r.capacity },
    { key: 'price', header: t('rooms.basePrice'), render: (r) => `$${r.basePrice.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (r) => <StatusBadge status={r.status} domain="room" /> },
    {
      key: 'actions',
      header: t('common.actions'),
      render: (r) =>
        hasPermission('Rooms.ManageStatus') ? (
          <TextField
            select
            size="small"
            value={r.status}
            onChange={(e) => statusMutation.mutate({ id: r.id, status: Number(e.target.value) })}
            sx={{ minWidth: 130 }}
          >
            <MenuItem value={1}>{t('statusLabels.Available')}</MenuItem>
            <MenuItem value={2}>{t('statusLabels.Occupied')}</MenuItem>
            <MenuItem value={3}>{t('statusLabels.Reserved')}</MenuItem>
            <MenuItem value={4}>{t('statusLabels.Cleaning')}</MenuItem>
            <MenuItem value={5}>{t('statusLabels.Maintenance')}</MenuItem>
            <MenuItem value={6}>{t('statusLabels.OutOfService')}</MenuItem>
          </TextField>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('rooms.title')}
        actions={
          <>
            <ToggleButtonGroup value={viewMode} exclusive onChange={(_, v) => v && setViewMode(v)} size="small">
              <ToggleButton value="floor">
                <MapIcon size={16} />
                <Box component="span" sx={{ mx: 0.5 }}>{t('rooms.floorMapView')}</Box>
              </ToggleButton>
              <ToggleButton value="cards">
                <LayoutGrid size={16} />
                <Box component="span" sx={{ mx: 0.5 }}>{t('rooms.cardsView')}</Box>
              </ToggleButton>
              <ToggleButton value="table">
                <TableIcon size={16} />
                <Box component="span" sx={{ mx: 0.5 }}>{t('rooms.tableView')}</Box>
              </ToggleButton>
            </ToggleButtonGroup>

            {hasPermission('Rooms.Create') && (
              <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setDialogOpen(true)}>
                {t('rooms.addRoom')}
              </Button>
            )}
          </>
        }
      />

      {viewMode === 'table' && (
        <DataTable
          columns={columns}
          rows={rooms}
          totalCount={data?.totalCount ?? 0}
          pageNumber={page}
          pageSize={50}
          onPageChange={setPage}
          search={search}
          onSearchChange={setSearch}
          loading={isLoading}
          getRowKey={(r) => r.id}
        />
      )}

      {viewMode === 'cards' && (
        <Grid container spacing={2}>
          {rooms.map((room) => (
            <Grid size={{ xs: 12, sm: 6, md: 4, lg: 3 }} key={room.id}>
              <Card sx={{ borderTop: `4px solid ${STATUS_COLORS[room.status] || '#0F2540'}` }}>
                <CardContent>
                  <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 1 }}>
                    <Typography variant="h6" sx={{ fontWeight: 800 }}>
                      {room.roomNumber}
                    </Typography>
                    <StatusBadge status={room.status} domain="room" />
                  </Box>
                  <Typography variant="body2" color="text.secondary">
                    {room.roomTypeName} • {t('rooms.floor')} {room.floor}
                  </Typography>
                  <Typography variant="subtitle1" color="primary.main" sx={{ fontWeight: 700 }}>
                    ${room.basePrice}/night
                  </Typography>
                  <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap', mt: 1.5 }}>
                    {room.amenities.map((a) => (
                      <Chip key={a} label={a} size="small" variant="outlined" />
                    ))}
                  </Box>
                </CardContent>
              </Card>
            </Grid>
          ))}
        </Grid>
      )}

      {viewMode === 'floor' && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
          {floors.map((floor) => (
            <Card key={floor}>
              <CardContent>
                <Typography variant="h6" color="primary.main" sx={{ fontWeight: 700 }}>
                  {t('rooms.floor')} {floor}
                </Typography>
                <Grid container spacing={2}>
                  {rooms
                    .filter((r) => r.floor === floor)
                    .map((room) => (
                      <Grid size={{ xs: 6, sm: 4, md: 2.4 }} key={room.id}>
                        <Box
                          sx={{
                            p: 2,
                            borderRadius: 2,
                            border: `2px solid ${STATUS_COLORS[room.status] || '#ccc'}`,
                            bgcolor: `${STATUS_COLORS[room.status] || '#ccc'}10`,
                            textAlign: 'center',
                          }}
                        >
                          <Typography variant="h6" sx={{ fontWeight: 800 }}>
                            {room.roomNumber}
                          </Typography>
                          <Typography variant="caption" color="text.secondary" sx={{ mb: 1 }}>
                            {room.roomTypeName}
                          </Typography>
                          <StatusBadge status={room.status} domain="room" />
                        </Box>
                      </Grid>
                    ))}
                </Grid>
              </CardContent>
            </Card>
          ))}
        </Box>
      )}

      <Dialog open={dialogOpen} onClose={() => setDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>{t('rooms.addRoom')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField label={t('rooms.roomNumber')} value={form.roomNumber} onChange={(e) => setForm({ ...form, roomNumber: e.target.value })} />
          <TextField type="number" label={t('rooms.floor')} value={form.floor} onChange={(e) => setForm({ ...form, floor: Number(e.target.value) })} />
          <TextField
            select
            label={t('rooms.roomType')}
            value={form.roomTypeId}
            onChange={(e) => {
              const rt = roomTypes.find((x) => x.id === Number(e.target.value));
              setForm({ ...form, roomTypeId: Number(e.target.value), basePrice: rt?.basePricePerNight ?? form.basePrice, capacity: rt?.maxAdults ?? form.capacity });
            }}
          >
            {roomTypes.map((rt) => (
              <MenuItem key={rt.id} value={rt.id}>
                {rt.name} (${rt.basePricePerNight})
              </MenuItem>
            ))}
          </TextField>
          <TextField type="number" label={t('rooms.capacity')} value={form.capacity} onChange={(e) => setForm({ ...form, capacity: Number(e.target.value) })} />
          <TextField type="number" label={t('rooms.basePrice')} value={form.basePrice} onChange={(e) => setForm({ ...form, basePrice: Number(e.target.value) })} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDialogOpen(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createMutation.mutate()} disabled={createMutation.isPending}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

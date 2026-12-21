import React, { useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Tab,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Tabs,
  TextField,
  Typography,
} from '@mui/material';
import { LogIn, LogOut } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { StatusBadge } from '../../components/common/StatusBadge';

export const FrontDeskPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [tab, setTab] = useState(0);
  const [checkInId, setCheckInId] = useState<number | null>(null);
  const [idMethod, setIdMethod] = useState('Passport');
  const [deposit, setDeposit] = useState(100);
  const [msg, setMsg] = useState<string | null>(null);

  const { data: arrivals = [] } = useQuery<any[]>({
    queryKey: ['frontdesk-arrivals'],
    queryFn: async () => (await apiClient.get('/front-desk/arrivals')).data,
  });

  const { data: departures = [] } = useQuery<any[]>({
    queryKey: ['frontdesk-departures'],
    queryFn: async () => (await apiClient.get('/front-desk/departures')).data,
  });

  const checkInMutation = useMutation({
    mutationFn: async () =>
      apiClient.post('/front-desk/check-in', {
        reservationId: checkInId,
        idVerifiedMethod: idMethod,
        securityDeposit: deposit,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['frontdesk-arrivals'] });
      qc.invalidateQueries({ queryKey: ['frontdesk-departures'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
      setCheckInId(null);
      setMsg('Check-In completed successfully.');
    },
    onError: (err: any) => setMsg(err.response?.data?.detail || t('common.error')),
  });

  const checkOutMutation = useMutation({
    mutationFn: async (reservationId: number) =>
      apiClient.post('/front-desk/check-out', { reservationId }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['frontdesk-departures'] });
      qc.invalidateQueries({ queryKey: ['rooms'] });
      qc.invalidateQueries({ queryKey: ['housekeeping'] });
      setMsg('Check-Out completed. Housekeeping task created.');
    },
    onError: (err: any) => setMsg(err.response?.data?.detail || t('common.error')),
  });

  const rows = tab === 0 ? arrivals : departures;

  return (
    <Box>
      <PageHeader title={t('frontDesk.title')} />
      {msg && (
        <Alert severity="info" onClose={() => setMsg(null)} sx={{ mb: 2 }}>
          {msg}
        </Alert>
      )}

      <Card>
        <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ borderBottom: '1px solid #E6EBF2', px: 2 }}>
          <Tab label={`${t('frontDesk.arrivals')} (${arrivals.length})`} />
          <Tab label={`${t('frontDesk.departures')} (${departures.length})`} />
        </Tabs>
        <CardContent>
          <Table size="small">
            <TableHead>
              <TableRow>
                <TableCell>{t('reservations.reservationNumber')}</TableCell>
                <TableCell>{t('reservations.guest')}</TableCell>
                <TableCell>{t('nav.rooms')}</TableCell>
                <TableCell>{t('common.status')}</TableCell>
                <TableCell align="right">{t('common.actions')}</TableCell>
              </TableRow>
            </TableHead>
            <TableBody>
              {rows.length === 0 ? (
                <TableRow>
                  <TableCell colSpan={5} align="center" sx={{ py: 4 }}>
                    <Typography color="text.secondary">{t('common.noData')}</Typography>
                  </TableCell>
                </TableRow>
              ) : (
                rows.map((r) => (
                  <TableRow key={r.id}>
                    <TableCell sx={{ fontWeight: 700 }}>{r.reservationNumber}</TableCell>
                    <TableCell>{r.guestName}</TableCell>
                    <TableCell>
                      {(r.rooms ?? []).map((rm: string) => (
                        <Chip key={rm} label={rm} size="small" sx={{ mr: 0.5 }} />
                      ))}
                    </TableCell>
                    <TableCell>
                      <StatusBadge status={r.status} domain="reservation" />
                    </TableCell>
                    <TableCell align="right">
                      {tab === 0 ? (
                        <Button size="small" variant="contained" startIcon={<LogIn size={15} />} onClick={() => setCheckInId(r.id)}>
                          {t('frontDesk.checkInAction')}
                        </Button>
                      ) : (
                        <Button size="small" variant="contained" color="secondary" startIcon={<LogOut size={15} />} onClick={() => checkOutMutation.mutate(r.id)}>
                          {t('frontDesk.checkOutAction')}
                        </Button>
                      )}
                    </TableCell>
                  </TableRow>
                ))
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Dialog open={checkInId !== null} onClose={() => setCheckInId(null)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('frontDesk.checkInAction')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField label={t('frontDesk.idVerified')} value={idMethod} onChange={(e) => setIdMethod(e.target.value)} />
          <TextField type="number" label={t('frontDesk.securityDeposit')} value={deposit} onChange={(e) => setDeposit(Number(e.target.value))} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCheckInId(null)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => checkInMutation.mutate()} disabled={checkInMutation.isPending}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

import React from 'react';
import {
  Alert,
  Box,
  Card,
  CardContent,
  CircularProgress,
  Grid,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material';
import { BedDouble, CalendarCheck, DollarSign, Percent, Sparkles, TrendingUp, AlertTriangle } from 'lucide-react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { StatusBadge } from '../../components/common/StatusBadge';

interface DashboardSummary {
  totalRooms: number;
  availableRooms: number;
  occupiedRooms: number;
  cleaningRooms: number;
  maintenanceRooms: number;
  outOfServiceRooms: number;
  occupancyRate: number;
  activeReservations: number;
  expectedArrivalsToday: number;
  expectedDeparturesToday: number;
  totalRevenue: number | null;
  totalPayments: number | null;
  totalExpenses: number | null;
  netRevenue: number | null;
  unreadNotificationsCount: number;
  lowStockItemsCount: number;
  revenueChart: Array<{ label: string; revenue: number; expenses: number }>;
  recentReservations: Array<{
    id: number;
    reservationNumber: string;
    guestName: string;
    checkInDate: string;
    checkOutDate: string;
    status: number;
    totalAmount: number;
  }>;
}

export const DashboardPage: React.FC = () => {
  const { t } = useTranslation();

  const { data, isLoading, isError } = useQuery({
    queryKey: ['dashboard-summary'],
    queryFn: async () => (await apiClient.get<DashboardSummary>('/dashboard/summary')).data,
  });

  if (isLoading) {
    return (
      <Box sx={{ display: 'flex', justifyContent: 'center', py: 10 }}>
        <CircularProgress />
      </Box>
    );
  }

  if (isError || !data) {
    return <Alert severity="error">{t('common.error')}</Alert>;
  }

  const kpis = [
    { label: t('dashboard.totalRooms'), value: data.totalRooms, icon: <BedDouble size={22} />, color: '#0F2540' },
    { label: t('dashboard.availableRooms'), value: data.availableRooms, icon: <BedDouble size={22} />, color: '#2E7D32' },
    { label: t('dashboard.occupiedRooms'), value: data.occupiedRooms, icon: <BedDouble size={22} />, color: '#D32F2F' },
    { label: t('dashboard.cleaningRooms'), value: data.cleaningRooms, icon: <Sparkles size={22} />, color: '#ED6C02' },
    { label: t('dashboard.occupancyRate'), value: `${data.occupancyRate}%`, icon: <Percent size={22} />, color: '#0288D1' },
    { label: t('dashboard.activeReservations'), value: data.activeReservations, icon: <CalendarCheck size={22} />, color: '#0F2540' },
    ...(data.totalRevenue !== null
      ? [
          { label: t('dashboard.totalRevenue'), value: `$${data.totalRevenue.toLocaleString()}`, icon: <DollarSign size={22} />, color: '#C9A227' },
          { label: t('dashboard.netRevenue'), value: `$${(data.netRevenue ?? 0).toLocaleString()}`, icon: <TrendingUp size={22} />, color: '#2E7D32' },
        ]
      : []),
  ];

  return (
    <Box>
      <PageHeader title={t('dashboard.title')} />

      {data.lowStockItemsCount > 0 && (
        <Alert severity="warning" icon={<AlertTriangle size={20} />} sx={{ mb: 3 }}>
          {t('dashboard.lowStockAlerts')}: {data.lowStockItemsCount}
        </Alert>
      )}

      <Grid container spacing={2.5} sx={{ mb: 3 }}>
        {kpis.map((kpi, idx) => (
          <Grid size={{ xs: 12, sm: 6, md: 3 }} key={idx}>
            <Card>
              <CardContent sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                <Box>
                  <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>
                    {kpi.label}
                  </Typography>
                  <Typography variant="h5" color="primary.main" sx={{ fontWeight: 800, mt: 0.5 }}>
                    {kpi.value}
                  </Typography>
                </Box>
                <Box
                  sx={{
                    width: 46,
                    height: 46,
                    borderRadius: 2.5,
                    bgcolor: `${kpi.color}15`,
                    color: kpi.color,
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                  }}
                >
                  {kpi.icon}
                </Box>
              </CardContent>
            </Card>
          </Grid>
        ))}
      </Grid>

      <Grid container spacing={3}>
        {data.revenueChart.length > 0 && (
          <Grid size={{ xs: 12, lg: 7 }}>
            <Card sx={{ height: '100%' }}>
              <CardContent>
                <Typography variant="h6" sx={{ mb: 2 }}>
                  {t('dashboard.revenueVsExpenses')}
                </Typography>
                <Box dir="ltr">
                  <ResponsiveContainer width="100%" height={300}>
                    <BarChart data={data.revenueChart}>
                      <CartesianGrid strokeDasharray="3 3" />
                      <XAxis dataKey="label" />
                      <YAxis />
                      <Tooltip />
                      <Legend />
                      <Bar dataKey="revenue" name={t('dashboard.totalRevenue')} fill="#0F2540" radius={[4, 4, 0, 0]} />
                      <Bar dataKey="expenses" name={t('dashboard.totalExpenses')} fill="#C9A227" radius={[4, 4, 0, 0]} />
                    </BarChart>
                  </ResponsiveContainer>
                </Box>
              </CardContent>
            </Card>
          </Grid>
        )}

        <Grid size={{ xs: 12, lg: data.revenueChart.length > 0 ? 5 : 12 }}>
          <Card sx={{ height: '100%' }}>
            <CardContent>
              <Typography variant="h6" sx={{ mb: 2 }}>
                {t('dashboard.recentReservations')}
              </Typography>
              <Table size="small">
                <TableHead>
                  <TableRow>
                    <TableCell>{t('reservations.reservationNumber')}</TableCell>
                    <TableCell>{t('reservations.guest')}</TableCell>
                    <TableCell>{t('common.status')}</TableCell>
                    <TableCell sx={{ textAlign: 'end' }}>{t('common.total')}</TableCell>
                  </TableRow>
                </TableHead>
                <TableBody>
                  {data.recentReservations.map((r) => (
                    <TableRow key={r.id}>
                      <TableCell sx={{ fontWeight: 600 }}>{r.reservationNumber}</TableCell>
                      <TableCell>{r.guestName}</TableCell>
                      <TableCell>
                        <StatusBadge status={r.status} domain="reservation" />
                      </TableCell>
                      <TableCell sx={{ textAlign: 'end' }}>${r.totalAmount.toFixed(2)}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </Grid>
      </Grid>
    </Box>
  );
};

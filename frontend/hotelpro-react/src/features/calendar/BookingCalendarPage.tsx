import React, { useState } from 'react';
import {
  Box,
  Card,
  CardContent,
  Chip,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  ToggleButton,
  ToggleButtonGroup,
  Typography,
} from '@mui/material';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import dayjs from 'dayjs';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';

interface CalendarBooking {
  reservationId: number;
  reservationNumber: string;
  roomId: number;
  roomNumber: string;
  guestName: string;
  checkInDate: string;
  checkOutDate: string;
  status: number;
}

const STATUS_BG: Record<number, string> = {
  1: '#ED6C02',
  2: '#0288D1',
  3: '#2E7D32',
  4: '#526071',
};

export const BookingCalendarPage: React.FC = () => {
  const { t } = useTranslation();
  const [rangeMode, setRangeMode] = useState<'day' | 'week' | 'month'>('week');
  const startDate = dayjs().startOf('day');
  const daysCount = rangeMode === 'day' ? 1 : rangeMode === 'week' ? 7 : 30;
  const endDate = startDate.add(daysCount, 'day');

  const days = Array.from({ length: daysCount }, (_, i) => startDate.add(i, 'day'));

  const { data: roomsData } = useQuery({
    queryKey: ['calendar-rooms'],
    queryFn: async () => (await apiClient.get('/rooms', { params: { pageSize: 100 } })).data,
  });

  const { data: bookings = [] } = useQuery<CalendarBooking[]>({
    queryKey: ['calendar-bookings', startDate.format('YYYY-MM-DD'), endDate.format('YYYY-MM-DD')],
    queryFn: async () =>
      (
        await apiClient.get('/reservations/calendar', {
          params: { startDate: startDate.format('YYYY-MM-DD'), endDate: endDate.format('YYYY-MM-DD') },
        })
      ).data,
  });

  const rooms: Array<{ id: number; roomNumber: string; roomTypeName: string }> = roomsData?.items ?? [];

  return (
    <Box>
      <PageHeader
        title={t('nav.calendar')}
        actions={
          <ToggleButtonGroup value={rangeMode} exclusive onChange={(_, v) => v && setRangeMode(v)} size="small">
            <ToggleButton value="day">Day</ToggleButton>
            <ToggleButton value="week">Week</ToggleButton>
            <ToggleButton value="month">Month</ToggleButton>
          </ToggleButtonGroup>
        }
      />

      <Card>
        <CardContent sx={{ p: 0 }}>
          <TableContainer component={Paper} elevation={0}>
            <Table size="small">
              <TableHead sx={{ bgcolor: '#0F2540' }}>
                <TableRow>
                  <TableCell sx={{ color: '#FFFFFF', fontWeight: 700, minWidth: 130 }}>{t('rooms.roomNumber')}</TableCell>
                  {days.map((d) => (
                    <TableCell key={d.format('YYYY-MM-DD')} align="center" sx={{ color: '#FFFFFF', fontWeight: 600, minWidth: 90 }}>
                      {d.format('MMM DD')}
                    </TableCell>
                  ))}
                </TableRow>
              </TableHead>
              <TableBody>
                {rooms.map((room) => (
                  <TableRow key={room.id} hover>
                    <TableCell sx={{ fontWeight: 700 }}>
                      {room.roomNumber}
                      <Typography variant="caption" color="text.secondary">
                        {room.roomTypeName}
                      </Typography>
                    </TableCell>
                    {days.map((d) => {
                      const dStr = d.format('YYYY-MM-DD');
                      const booking = bookings.find(
                        (b) => b.roomId === room.id && b.checkInDate <= dStr && b.checkOutDate > dStr
                      );
                      return (
                        <TableCell key={dStr} align="center" sx={{ p: 0.5, borderLeft: '1px solid #EEF2F6' }}>
                          {booking ? (
                            <Chip
                              size="small"
                              label={booking.guestName.split(' ')[0]}
                              sx={{
                                bgcolor: STATUS_BG[booking.status] || '#0F2540',
                                color: '#FFFFFF',
                                fontWeight: 600,
                                width: '100%',
                                fontSize: '0.7rem',
                              }}
                            />
                          ) : null}
                        </TableCell>
                      );
                    })}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </TableContainer>
        </CardContent>
      </Card>
    </Box>
  );
};

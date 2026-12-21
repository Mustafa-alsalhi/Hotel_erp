import React from 'react';
import { Chip } from '@mui/material';
import { useTranslation } from 'react-i18next';

const STATUS_MAP: Record<string, { label: string; color: 'default' | 'primary' | 'secondary' | 'error' | 'info' | 'success' | 'warning' }> = {
  // RoomStatus (1..6)
  '1_room': { label: 'Available', color: 'success' },
  '2_room': { label: 'Occupied', color: 'error' },
  '3_room': { label: 'Reserved', color: 'info' },
  '4_room': { label: 'Cleaning', color: 'warning' },
  '5_room': { label: 'Maintenance', color: 'secondary' },
  '6_room': { label: 'OutOfService', color: 'default' },
  // ReservationStatus (1..6)
  '1_reservation': { label: 'Pending', color: 'warning' },
  '2_reservation': { label: 'Confirmed', color: 'info' },
  '3_reservation': { label: 'CheckedIn', color: 'success' },
  '4_reservation': { label: 'CheckedOut', color: 'default' },
  '5_reservation': { label: 'Cancelled', color: 'error' },
  '6_reservation': { label: 'NoShow', color: 'default' },
  // InvoiceStatus (1..5)
  '1_invoice': { label: 'Draft', color: 'default' },
  '2_invoice': { label: 'Issued', color: 'info' },
  '3_invoice': { label: 'PartiallyPaid', color: 'warning' },
  '4_invoice': { label: 'Paid', color: 'success' },
  '5_invoice': { label: 'Cancelled', color: 'error' },
  // Generic string statuses
  Available: { label: 'Available', color: 'success' },
  Occupied: { label: 'Occupied', color: 'error' },
  Reserved: { label: 'Reserved', color: 'info' },
  Cleaning: { label: 'Cleaning', color: 'warning' },
  Maintenance: { label: 'Maintenance', color: 'secondary' },
  OutOfService: { label: 'OutOfService', color: 'default' },
  Pending: { label: 'Pending', color: 'warning' },
  Confirmed: { label: 'Confirmed', color: 'info' },
  CheckedIn: { label: 'CheckedIn', color: 'success' },
  CheckedOut: { label: 'CheckedOut', color: 'default' },
  Cancelled: { label: 'Cancelled', color: 'error' },
  Paid: { label: 'Paid', color: 'success' },
  PartiallyPaid: { label: 'PartiallyPaid', color: 'warning' },
  Issued: { label: 'Issued', color: 'info' },
  Completed: { label: 'Completed', color: 'success' },
  InProgress: { label: 'InProgress', color: 'info' },
  Assigned: { label: 'Assigned', color: 'primary' },
  Open: { label: 'Open', color: 'error' },
  Resolved: { label: 'Resolved', color: 'info' },
  Closed: { label: 'Closed', color: 'success' },
  Approved: { label: 'Approved', color: 'success' },
  Rejected: { label: 'Rejected', color: 'error' },
  Received: { label: 'Received', color: 'success' },
};

interface StatusBadgeProps {
  status: string | number;
  domain?: 'room' | 'reservation' | 'invoice';
}

export const StatusBadge: React.FC<StatusBadgeProps> = ({ status, domain }) => {
  const { t } = useTranslation();
  const key = domain && typeof status === 'number' ? `${status}_${domain}` : String(status);
  const cfg = STATUS_MAP[key] || { label: String(status), color: 'default' as const };
  return (
    <Chip
      size="small"
      color={cfg.color}
      label={t(`statusLabels.${cfg.label}`, cfg.label)}
      sx={{ fontWeight: 600, fontSize: '0.75rem' }}
    />
  );
};

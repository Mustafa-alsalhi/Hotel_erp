import React, { useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  MenuItem,
  Tab,
  Tabs,
  TextField,
  Typography,
} from '@mui/material';
import { DollarSign, RotateCcw } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const BillingPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [tab, setTab] = useState(0);
  const [page, setPage] = useState(1);
  const [payInvoice, setPayInvoice] = useState<any | null>(null);
  const [payAmount, setPayAmount] = useState(0);
  const [payMethod, setPayMethod] = useState(2);
  const [reverseTarget, setReverseTarget] = useState<number | null>(null);
  const [reverseReason, setReverseReason] = useState('');
  const [msg, setMsg] = useState<string | null>(null);

  const { data: invoicesData, isLoading: loadingInvoices } = useQuery({
    queryKey: ['invoices', page],
    queryFn: async () => (await apiClient.get('/billing/invoices', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 0,
  });

  const { data: paymentsData, isLoading: loadingPayments } = useQuery({
    queryKey: ['payments', page],
    queryFn: async () => (await apiClient.get('/billing/payments', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 1,
  });

  const payMutation = useMutation({
    mutationFn: async () =>
      apiClient.post('/billing/payments', {
        invoiceId: payInvoice.id,
        amount: payAmount,
        paymentMethod: payMethod,
        idempotencyKey: `PAY-${payInvoice.id}-${Date.now()}`,
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['invoices'] });
      qc.invalidateQueries({ queryKey: ['payments'] });
      setPayInvoice(null);
      setMsg('Payment recorded successfully.');
    },
    onError: (err: any) => setMsg(err.response?.data?.detail || t('common.error')),
  });

  const reverseMutation = useMutation({
    mutationFn: async () => apiClient.post(`/billing/payments/${reverseTarget}/reverse`, { reason: reverseReason }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['invoices'] });
      qc.invalidateQueries({ queryKey: ['payments'] });
      setReverseTarget(null);
      setReverseReason('');
      setMsg('Payment reversed.');
    },
    onError: (err: any) => setMsg(err.response?.data?.detail || t('common.error')),
  });

  const invoiceCols: ColumnDef<any>[] = [
    { key: 'num', header: t('billing.invoiceNumber'), render: (i) => <Typography sx={{ fontWeight: 700 }}>{i.invoiceNumber}</Typography> },
    { key: 'guest', header: t('reservations.guest'), render: (i) => i.guestName },
    { key: 'total', header: t('common.total'), render: (i) => `$${i.totalAmount.toFixed(2)}` },
    { key: 'paid', header: t('billing.paidAmount'), render: (i) => `$${i.paidAmount.toFixed(2)}` },
    { key: 'bal', header: t('billing.balanceDue'), render: (i) => `$${i.balanceDue.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (i) => <StatusBadge status={i.status} domain="invoice" /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (i) =>
        i.balanceDue > 0 ? (
          <Button
            size="small"
            variant="contained"
            startIcon={<DollarSign size={14} />}
            onClick={() => {
              setPayInvoice(i);
              setPayAmount(i.balanceDue);
            }}
          >
            {t('billing.recordPayment')}
          </Button>
        ) : null,
    },
  ];

  const paymentCols: ColumnDef<any>[] = [
    { key: 'num', header: 'Payment #', render: (p) => <Typography sx={{ fontWeight: 700 }}>{p.paymentNumber}</Typography> },
    { key: 'inv', header: t('billing.invoiceNumber'), render: (p) => p.invoiceNumber },
    { key: 'amt', header: t('billing.amount'), render: (p) => `$${p.amount.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (p) => <StatusBadge status={p.isReversed ? 'Cancelled' : 'Paid'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (p) =>
        !p.isReversed ? (
          <Button size="small" color="error" startIcon={<RotateCcw size={14} />} onClick={() => setReverseTarget(p.id)}>
            {t('billing.reversePayment')}
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader title={t('billing.title')} />
      {msg && (
        <Alert severity="info" onClose={() => setMsg(null)} sx={{ mb: 2 }}>
          {msg}
        </Alert>
      )}

      <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2 }}>
        <Tab label={t('billing.invoices')} />
        <Tab label={t('billing.payments')} />
      </Tabs>

      {tab === 0 ? (
        <DataTable
          columns={invoiceCols}
          rows={invoicesData?.items ?? []}
          totalCount={invoicesData?.totalCount ?? 0}
          pageNumber={page}
          pageSize={20}
          onPageChange={setPage}
          loading={loadingInvoices}
          getRowKey={(i) => i.id}
        />
      ) : (
        <DataTable
          columns={paymentCols}
          rows={paymentsData?.items ?? []}
          totalCount={paymentsData?.totalCount ?? 0}
          pageNumber={page}
          pageSize={20}
          onPageChange={setPage}
          loading={loadingPayments}
          getRowKey={(p) => p.id}
        />
      )}

      <Dialog open={payInvoice !== null} onClose={() => setPayInvoice(null)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('billing.recordPayment')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField type="number" label={t('billing.amount')} value={payAmount} onChange={(e) => setPayAmount(Number(e.target.value))} />
          <TextField select label={t('billing.paymentMethod')} value={payMethod} onChange={(e) => setPayMethod(Number(e.target.value))}>
            <MenuItem value={1}>Cash</MenuItem>
            <MenuItem value={2}>Card</MenuItem>
            <MenuItem value={3}>Bank Transfer</MenuItem>
            <MenuItem value={4}>Other</MenuItem>
          </TextField>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPayInvoice(null)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => payMutation.mutate()}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={reverseTarget !== null} onClose={() => setReverseTarget(null)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('billing.reversePayment')}</DialogTitle>
        <DialogContent sx={{ pt: '12px !important' }}>
          <TextField fullWidth label={t('billing.reversalReason')} value={reverseReason} onChange={(e) => setReverseReason(e.target.value)} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setReverseTarget(null)}>{t('common.cancel')}</Button>
          <Button color="error" variant="contained" onClick={() => reverseMutation.mutate()} disabled={!reverseReason.trim()}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

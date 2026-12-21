import React, { useState } from 'react';
import { Alert, Box, Button, Chip, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Tab, Tabs, TextField } from '@mui/material';
import { ArrowDownUp, PackageCheck } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const InventoryPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [tab, setTab] = useState(0);
  const [page, setPage] = useState(1);
  const [txItem, setTxItem] = useState<any | null>(null);
  const [txType, setTxType] = useState(2); // Usage
  const [txQty, setTxQty] = useState(1);
  const [msg, setMsg] = useState<string | null>(null);

  const { data: itemsData, isLoading: loadingItems } = useQuery({
    queryKey: ['inventory-items', page],
    queryFn: async () => (await apiClient.get('/inventory/items', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 0,
  });

  const { data: txData, isLoading: loadingTx } = useQuery({
    queryKey: ['inventory-transactions', page],
    queryFn: async () => (await apiClient.get('/inventory/transactions', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 1,
  });

  const { data: poData, isLoading: loadingPo } = useQuery({
    queryKey: ['inventory-pos', page],
    queryFn: async () => (await apiClient.get('/inventory/purchase-orders', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 2,
  });

  const txMutation = useMutation({
    mutationFn: async () =>
      apiClient.post('/inventory/transactions', {
        inventoryItemId: txItem.id,
        transactionType: txType,
        quantity: txQty,
        notes: 'Manual stock movement',
      }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['inventory-items'] });
      qc.invalidateQueries({ queryKey: ['inventory-transactions'] });
      setTxItem(null);
      setMsg('Stock transaction recorded.');
    },
    onError: (err: any) => setMsg(err.response?.data?.detail || t('common.error')),
  });

  const receivePoMutation = useMutation({
    mutationFn: async (id: number) => apiClient.post(`/inventory/purchase-orders/${id}/receive`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['inventory-pos'] });
      qc.invalidateQueries({ queryKey: ['inventory-items'] });
      setMsg('Purchase order received and stock updated.');
    },
  });

  const itemCols: ColumnDef<any>[] = [
    { key: 'sku', header: 'SKU', render: (i) => i.sku },
    { key: 'name', header: 'Item', render: (i) => i.name },
    { key: 'cat', header: 'Category', render: (i) => i.categoryName },
    {
      key: 'qty',
      header: 'On Hand',
      render: (i) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
          <span>{i.quantityOnHand} {i.unit}</span>
          {i.isLowStock && <Chip label="Low Stock" color="error" size="small" />}
        </Box>
      ),
    },
    { key: 'min', header: 'Min Level', render: (i) => i.minimumStockLevel },
    {
      key: 'act',
      header: t('common.actions'),
      render: (i) => (
        <Button size="small" startIcon={<ArrowDownUp size={14} />} onClick={() => setTxItem(i)}>
          Stock Movement
        </Button>
      ),
    },
  ];

  const txCols: ColumnDef<any>[] = [
    { key: 'date', header: t('common.date'), render: (x) => new Date(x.transactionDate).toLocaleString() },
    { key: 'item', header: 'Item', render: (x) => `${x.itemName} (${x.sku})` },
    { key: 'qty', header: 'Qty', render: (x) => x.quantity },
    { key: 'before', header: 'Before', render: (x) => x.quantityBefore },
    { key: 'after', header: 'After', render: (x) => x.quantityAfter },
  ];

  const poCols: ColumnDef<any>[] = [
    { key: 'num', header: 'Order #', render: (p) => p.orderNumber },
    { key: 'sup', header: 'Supplier', render: (p) => p.supplierName },
    { key: 'total', header: t('common.total'), render: (p) => `$${p.totalAmount.toFixed(2)}` },
    { key: 'status', header: t('common.status'), render: (p) => <StatusBadge status={p.status === 5 ? 'Received' : 'Approved'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (p) =>
        p.status !== 5 ? (
          <Button size="small" variant="contained" startIcon={<PackageCheck size={14} />} onClick={() => receivePoMutation.mutate(p.id)}>
            Receive
          </Button>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader title={t('nav.inventory')} />
      {msg && (
        <Alert severity="info" onClose={() => setMsg(null)} sx={{ mb: 2 }}>
          {msg}
        </Alert>
      )}

      <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2 }}>
        <Tab label="Inventory Items" />
        <Tab label="Stock Transactions" />
        <Tab label="Purchase Orders" />
      </Tabs>

      {tab === 0 && (
        <DataTable columns={itemCols} rows={itemsData?.items ?? []} totalCount={itemsData?.totalCount ?? 0} pageNumber={page} pageSize={20} onPageChange={setPage} loading={loadingItems} getRowKey={(i) => i.id} />
      )}
      {tab === 1 && (
        <DataTable columns={txCols} rows={txData?.items ?? []} totalCount={txData?.totalCount ?? 0} pageNumber={page} pageSize={20} onPageChange={setPage} loading={loadingTx} getRowKey={(x) => x.id} />
      )}
      {tab === 2 && (
        <DataTable columns={poCols} rows={poData?.items ?? []} totalCount={poData?.totalCount ?? 0} pageNumber={page} pageSize={20} onPageChange={setPage} loading={loadingPo} getRowKey={(p) => p.id} />
      )}

      <Dialog open={txItem !== null} onClose={() => setTxItem(null)} maxWidth="xs" fullWidth>
        <DialogTitle>Stock Transaction: {txItem?.name}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField select label="Transaction Type" value={txType} onChange={(e) => setTxType(Number(e.target.value))}>
            <MenuItem value={2}>Usage (Outgoing)</MenuItem>
            <MenuItem value={3}>Adjustment In</MenuItem>
            <MenuItem value={4}>Adjustment Out</MenuItem>
            <MenuItem value={5}>Return (Incoming)</MenuItem>
          </TextField>
          <TextField type="number" label="Quantity" value={txQty} onChange={(e) => setTxQty(Number(e.target.value))} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setTxItem(null)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => txMutation.mutate()}>
            {t('common.confirm')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

import React, { useState } from 'react';
import { Box, Button, Card, CardContent, Grid, MenuItem, TextField, Typography } from '@mui/material';
import { Download } from 'lucide-react';
import { useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';

const REPORT_TYPES = [
  { value: 'occupancy', label: 'Occupancy Report' },
  { value: 'reservations', label: 'Reservations Report' },
  { value: 'revenue', label: 'Revenue Report' },
  { value: 'expenses', label: 'Expenses Report' },
  { value: 'payments', label: 'Payments Report' },
  { value: 'room-status', label: 'Room Status Report' },
  { value: 'guests', label: 'Guest Report' },
  { value: 'housekeeping', label: 'Housekeeping Report' },
  { value: 'maintenance', label: 'Maintenance Report' },
  { value: 'inventory', label: 'Inventory Report' },
  { value: 'employees', label: 'Employees Report' },
];

export const ReportsPage: React.FC = () => {
  const { t } = useTranslation();
  const [reportType, setReportType] = useState('occupancy');
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');

  const { data, isLoading } = useQuery({
    queryKey: ['report', reportType, page, search],
    queryFn: async () => (await apiClient.get(`/reports/${reportType}`, { params: { pageNumber: page, pageSize: 20, search } })).data,
  });

  const handleExportCsv = async () => {
    const res = await apiClient.get(`/reports/${reportType}/export`, { responseType: 'blob' });
    const url = window.URL.createObjectURL(new Blob([res.data]));
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', `hotelpro-${reportType}.csv`);
    document.body.appendChild(link);
    link.click();
    link.remove();
  };

  const headers: string[] = data?.headers ?? [];
  const columns: ColumnDef<Record<string, any>>[] = headers.map((h) => ({
    key: h,
    header: h,
    render: (row) => String(row[h] ?? '-'),
  }));

  return (
    <Box>
      <PageHeader
        title={t('nav.reports')}
        actions={
          <Button variant="contained" startIcon={<Download size={18} />} onClick={handleExportCsv}>
            {t('common.exportCsv')}
          </Button>
        }
      />

      <Card sx={{ mb: 3 }}>
        <CardContent sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center' }}>
          <TextField
            select
            size="small"
            label="Report Type"
            value={reportType}
            onChange={(e) => {
              setReportType(e.target.value);
              setPage(1);
            }}
            sx={{ minWidth: 260 }}
          >
            {REPORT_TYPES.map((rt) => (
              <MenuItem key={rt.value} value={rt.value}>
                {rt.label}
              </MenuItem>
            ))}
          </TextField>

          {data?.summary && (
            <Grid container spacing={2} sx={{ flex: 1 }}>
              {Object.entries(data.summary).map(([k, v]) => (
                <Grid size={{ xs: 6, sm: 4 }} key={k}>
                  <Typography variant="caption" color="text.secondary">
                    {k}
                  </Typography>
                  <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                    {String(v)}
                  </Typography>
                </Grid>
              ))}
            </Grid>
          )}
        </CardContent>
      </Card>

      <DataTable
        columns={columns}
        rows={data?.data?.items ?? []}
        totalCount={data?.data?.totalCount ?? 0}
        pageNumber={page}
        pageSize={20}
        onPageChange={setPage}
        search={search}
        onSearchChange={setSearch}
        loading={isLoading}
        getRowKey={(_, idx) => idx}
      />
    </Box>
  );
};

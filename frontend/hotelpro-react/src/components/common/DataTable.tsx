import React from 'react';
import {
  Box,
  CircularProgress,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TablePagination,
  TableRow,
  TextField,
  Typography,
  InputAdornment,
} from '@mui/material';
import { Search } from 'lucide-react';
import { useTranslation } from 'react-i18next';

export interface ColumnDef<T> {
  key: string;
  header: string;
  render: (row: T) => React.ReactNode;
  align?: 'left' | 'right' | 'center';
}

interface DataTableProps<T> {
  columns: ColumnDef<T>[];
  rows: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  onPageChange: (page: number) => void;
  onPageSizeChange?: (size: number) => void;
  search?: string;
  onSearchChange?: (value: string) => void;
  loading?: boolean;
  getRowKey: (row: T, index: number) => string | number;
  toolbarExtra?: React.ReactNode;
}

export function DataTable<T>({
  columns,
  rows,
  totalCount,
  pageNumber,
  pageSize,
  onPageChange,
  onPageSizeChange,
  search,
  onSearchChange,
  loading,
  getRowKey,
  toolbarExtra,
}: DataTableProps<T>) {
  const { t } = useTranslation();

  return (
    <Paper sx={{ overflow: 'hidden' }}>
      {(onSearchChange || toolbarExtra) && (
        <Box sx={{ p: 2, display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center', justifyContent: 'space-between', borderBottom: '1px solid #E6EBF2' }}>
          {onSearchChange ? (
            <TextField
              size="small"
              placeholder={t('common.search')}
              value={search ?? ''}
              onChange={(e) => onSearchChange(e.target.value)}
              sx={{ minWidth: 260 }}
              slotProps={{
                input: {
                  startAdornment: (
                    <InputAdornment position="start">
                      <Search size={16} />
                    </InputAdornment>
                  ),
                },
              }}
            />
          ) : (
            <Box />
          )}
          {toolbarExtra}
        </Box>
      )}

      <TableContainer>
        <Table size="small">
          <TableHead sx={{ bgcolor: '#F8FAFC' }}>
            <TableRow>
              {columns.map((col) => (
                <TableCell key={col.key} align={col.align ?? 'left'} sx={{ fontWeight: 700, py: 1.5, color: 'primary.main' }}>
                  {col.header}
                </TableCell>
              ))}
            </TableRow>
          </TableHead>
          <TableBody>
            {loading ? (
              <TableRow>
                <TableCell colSpan={columns.length} align="center" sx={{ py: 5 }}>
                  <CircularProgress size={28} />
                </TableCell>
              </TableRow>
            ) : rows.length === 0 ? (
              <TableRow>
                <TableCell colSpan={columns.length} align="center" sx={{ py: 5 }}>
                  <Typography color="text.secondary">{t('common.noData')}</Typography>
                </TableCell>
              </TableRow>
            ) : (
              rows.map((row, index) => (
                <TableRow key={getRowKey(row, index)} hover>
                  {columns.map((col) => (
                    <TableCell key={col.key} align={col.align ?? 'left'} sx={{ py: 1.25 }}>
                      {col.render(row)}
                    </TableCell>
                  ))}
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      <TablePagination
        component="div"
        count={totalCount}
        page={Math.max(0, pageNumber - 1)}
        onPageChange={(_, newPage) => onPageChange(newPage + 1)}
        rowsPerPage={pageSize}
        onRowsPerPageChange={(e) => onPageSizeChange?.(parseInt(e.target.value, 10))}
        rowsPerPageOptions={[10, 20, 50]}
      />
    </Paper>
  );
}

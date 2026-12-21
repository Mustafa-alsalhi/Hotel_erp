import React, { useState } from 'react';
import { Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, Tab, Tabs, TextField } from '@mui/material';
import { Plus } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import dayjs from 'dayjs';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const HrPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [tab, setTab] = useState(0);
  const [page, setPage] = useState(1);
  const [open, setOpen] = useState(false);
  const [form, setForm] = useState({
    employeeCode: '',
    departmentId: 1,
    firstName: '',
    lastName: '',
    jobTitle: '',
    email: '',
    phone: '',
    hireDate: dayjs().format('YYYY-MM-DD'),
    baseSalary: 3000,
    status: 1,
  });

  const { data: departments = [] } = useQuery<any[]>({
    queryKey: ['hr-departments'],
    queryFn: async () => (await apiClient.get('/hr/departments')).data,
  });

  const { data: employeesData, isLoading: loadingEmp } = useQuery({
    queryKey: ['hr-employees', page],
    queryFn: async () => (await apiClient.get('/hr/employees', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 0,
  });

  const { data: leavesData, isLoading: loadingLeaves } = useQuery({
    queryKey: ['hr-leaves', page],
    queryFn: async () => (await apiClient.get('/hr/leaves', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 1,
  });

  const createEmpMutation = useMutation({
    mutationFn: async () => apiClient.post('/hr/employees', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['hr-employees'] });
      setOpen(false);
    },
  });

  const reviewLeaveMutation = useMutation({
    mutationFn: async ({ id, approve }: { id: number; approve: boolean }) =>
      apiClient.post(`/hr/leaves/${id}/review`, { approve }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['hr-leaves'] }),
  });

  const empCols: ColumnDef<any>[] = [
    { key: 'code', header: 'Code', render: (e) => e.employeeCode },
    { key: 'name', header: 'Name', render: (e) => e.fullName },
    { key: 'dept', header: 'Department', render: (e) => e.departmentName },
    { key: 'job', header: 'Job Title', render: (e) => e.jobTitle },
    { key: 'email', header: t('auth.email'), render: (e) => e.email },
    { key: 'hire', header: 'Hire Date', render: (e) => e.hireDate },
  ];

  const leaveCols: ColumnDef<any>[] = [
    { key: 'emp', header: 'Employee', render: (l) => l.employeeName },
    { key: 'type', header: 'Type', render: (l) => l.leaveType },
    { key: 'dates', header: 'Dates', render: (l) => `${l.startDate} → ${l.endDate}` },
    { key: 'status', header: t('common.status'), render: (l) => <StatusBadge status={l.status === 2 ? 'Approved' : l.status === 3 ? 'Rejected' : 'Pending'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (l) =>
        l.status === 1 ? (
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Button size="small" color="success" onClick={() => reviewLeaveMutation.mutate({ id: l.id, approve: true })}>
              {t('common.approve')}
            </Button>
            <Button size="small" color="error" onClick={() => reviewLeaveMutation.mutate({ id: l.id, approve: false })}>
              {t('common.reject')}
            </Button>
          </Box>
        ) : null,
    },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.employees')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpen(true)}>
            {t('common.create')}
          </Button>
        }
      />

      <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2 }}>
        <Tab label="Employees" />
        <Tab label="Leave Requests" />
      </Tabs>

      {tab === 0 ? (
        <DataTable
          columns={empCols}
          rows={employeesData?.items ?? []}
          totalCount={employeesData?.totalCount ?? 0}
          pageNumber={page}
          pageSize={20}
          onPageChange={setPage}
          loading={loadingEmp}
          getRowKey={(e) => e.id}
        />
      ) : (
        <DataTable
          columns={leaveCols}
          rows={leavesData?.items ?? []}
          totalCount={leavesData?.totalCount ?? 0}
          pageNumber={page}
          pageSize={20}
          onPageChange={setPage}
          loading={loadingLeaves}
          getRowKey={(l) => l.id}
        />
      )}

      <Dialog open={open} onClose={() => setOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField label="Employee Code" value={form.employeeCode} onChange={(e) => setForm({ ...form, employeeCode: e.target.value })} />
          <TextField select label="Department" value={form.departmentId} onChange={(e) => setForm({ ...form, departmentId: Number(e.target.value) })}>
            {departments.map((d) => (
              <MenuItem key={d.id} value={d.id}>
                {d.name}
              </MenuItem>
            ))}
          </TextField>
          <TextField label="First Name" value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} />
          <TextField label="Last Name" value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} />
          <TextField label="Job Title" value={form.jobTitle} onChange={(e) => setForm({ ...form, jobTitle: e.target.value })} />
          <TextField label={t('auth.email')} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          <TextField label="Phone" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createEmpMutation.mutate()}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

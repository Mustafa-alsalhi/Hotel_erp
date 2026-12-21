import React, { useState } from 'react';
import {
  Box,
  Button,
  Checkbox,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControlLabel,
  MenuItem,
  Paper,
  Tab,
  Tabs,
  TextField,
  Typography,
} from '@mui/material';
import { Lock, Plus, Shield, Unlock } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';
import { DataTable, type ColumnDef } from '../../components/common/DataTable';
import { StatusBadge } from '../../components/common/StatusBadge';

export const UsersPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();
  const [tab, setTab] = useState(0);
  const [page, setPage] = useState(1);
  const [openCreate, setOpenCreate] = useState(false);
  const [selectedRole, setSelectedRole] = useState<any | null>(null);
  const [selectedPerms, setSelectedPerms] = useState<string[]>([]);
  const [form, setForm] = useState({ email: '', fullName: '', password: '', roles: ['Receptionist'] });

  const { data: usersData, isLoading: loadingUsers } = useQuery({
    queryKey: ['users', page],
    queryFn: async () => (await apiClient.get('/users', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 0,
  });

  const { data: roles = [] } = useQuery<any[]>({
    queryKey: ['roles'],
    queryFn: async () => (await apiClient.get('/users/roles')).data,
  });

  const { data: allPermissions = [] } = useQuery<any[]>({
    queryKey: ['all-permissions'],
    queryFn: async () => (await apiClient.get('/users/permissions')).data,
    enabled: tab === 1,
  });

  const { data: auditData, isLoading: loadingAudit } = useQuery({
    queryKey: ['audit-logs', page],
    queryFn: async () => (await apiClient.get('/users/audit-logs', { params: { pageNumber: page, pageSize: 20 } })).data,
    enabled: tab === 2,
  });

  const createMutation = useMutation({
    mutationFn: async () => apiClient.post('/users', form),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['users'] });
      setOpenCreate(false);
    },
  });

  const lockMutation = useMutation({
    mutationFn: async ({ id, lockAccount }: { id: number; lockAccount: boolean }) =>
      apiClient.post(`/users/${id}/lock`, null, { params: { lockAccount } }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['users'] }),
  });

  const savePermsMutation = useMutation({
    mutationFn: async () =>
      apiClient.put(`/users/roles/${selectedRole.id}/permissions`, { permissionCodes: selectedPerms }),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['roles'] });
      setSelectedRole(null);
    },
  });

  const openRolePermissions = async (role: any) => {
    const res = await apiClient.get<string[]>(`/users/roles/${role.id}/permissions`);
    setSelectedPerms(res.data);
    setSelectedRole(role);
  };

  const userCols: ColumnDef<any>[] = [
    { key: 'name', header: 'Name', render: (u) => u.fullName },
    { key: 'email', header: t('auth.email'), render: (u) => u.email },
    { key: 'roles', header: 'Roles', render: (u) => (u.roles ?? []).join(', ') },
    { key: 'status', header: t('common.status'), render: (u) => <StatusBadge status={u.isLockedOut ? 'Cancelled' : 'Available'} /> },
    {
      key: 'act',
      header: t('common.actions'),
      render: (u) => (
        <Button
          size="small"
          color={u.isLockedOut ? 'success' : 'error'}
          startIcon={u.isLockedOut ? <Unlock size={14} /> : <Lock size={14} />}
          onClick={() => lockMutation.mutate({ id: u.id, lockAccount: !u.isLockedOut })}
        >
          {u.isLockedOut ? 'Unlock' : 'Lock'}
        </Button>
      ),
    },
  ];

  const auditCols: ColumnDef<any>[] = [
    { key: 'time', header: t('common.date'), render: (a) => new Date(a.timestamp).toLocaleString() },
    { key: 'user', header: 'User', render: (a) => a.userEmail ?? '-' },
    { key: 'action', header: 'Action', render: (a) => a.action },
    { key: 'entity', header: 'Entity', render: (a) => `${a.entityName} #${a.entityId ?? ''}` },
    { key: 'details', header: 'Details', render: (a) => a.details ?? '-' },
  ];

  return (
    <Box>
      <PageHeader
        title={t('nav.users')}
        actions={
          <Button variant="contained" startIcon={<Plus size={18} />} onClick={() => setOpenCreate(true)}>
            {t('common.create')}
          </Button>
        }
      />

      <Tabs value={tab} onChange={(_, v) => setTab(v)} sx={{ mb: 2 }}>
        <Tab label="Users" />
        <Tab label="Roles & Permissions" />
        <Tab label="Audit Logs" />
      </Tabs>

      {tab === 0 && (
        <DataTable columns={userCols} rows={usersData?.items ?? []} totalCount={usersData?.totalCount ?? 0} pageNumber={page} pageSize={20} onPageChange={setPage} loading={loadingUsers} getRowKey={(u) => u.id} />
      )}

      {tab === 1 && (
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: 'repeat(3, 1fr)' }, gap: 2 }}>
          {roles.map((r) => (
            <Paper key={r.id} sx={{ p: 2.5, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <Box>
                <Typography sx={{ fontWeight: 700 }}>{r.name}</Typography>
                <Typography variant="caption" color="text.secondary">
                  {r.permissionCount} permissions
                </Typography>
              </Box>
              <Button size="small" variant="outlined" startIcon={<Shield size={15} />} onClick={() => openRolePermissions(r)}>
                Edit
              </Button>
            </Paper>
          ))}
        </Box>
      )}

      {tab === 2 && (
        <DataTable columns={auditCols} rows={auditData?.items ?? []} totalCount={auditData?.totalCount ?? 0} pageNumber={page} pageSize={20} onPageChange={setPage} loading={loadingAudit} getRowKey={(a) => a.id} />
      )}

      <Dialog open={openCreate} onClose={() => setOpenCreate(false)} maxWidth="xs" fullWidth>
        <DialogTitle>{t('common.create')}</DialogTitle>
        <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2, pt: '12px !important' }}>
          <TextField label="Full Name" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
          <TextField label={t('auth.email')} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          <TextField type="password" label={t('auth.password')} value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          <TextField select label="Role" value={form.roles[0]} onChange={(e) => setForm({ ...form, roles: [e.target.value] })}>
            {roles.map((r) => (
              <MenuItem key={r.id} value={r.name}>
                {r.name}
              </MenuItem>
            ))}
          </TextField>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpenCreate(false)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => createMutation.mutate()}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog open={selectedRole !== null} onClose={() => setSelectedRole(null)} maxWidth="md" fullWidth>
        <DialogTitle>Permissions: {selectedRole?.name}</DialogTitle>
        <DialogContent sx={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 1 }}>
          {allPermissions.map((p) => (
            <FormControlLabel
              key={p.code}
              control={
                <Checkbox
                  checked={selectedPerms.includes(p.code)}
                  onChange={(e) =>
                    setSelectedPerms((prev) =>
                      e.target.checked ? [...prev, p.code] : prev.filter((x) => x !== p.code)
                    )
                  }
                />
              }
              label={`${p.code} (${p.module})`}
            />
          ))}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSelectedRole(null)}>{t('common.cancel')}</Button>
          <Button variant="contained" onClick={() => savePermsMutation.mutate()}>
            {t('common.save')}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  );
};

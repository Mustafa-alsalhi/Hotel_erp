import React, { useEffect, useState } from 'react';
import { Alert, Box, Button, Card, CardContent, Grid, Switch, FormControlLabel, TextField } from '@mui/material';
import { Save } from 'lucide-react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';

export const SettingsPage: React.FC = () => {
  const { t } = useTranslation();
  const [form, setForm] = useState<any>(null);
  const [saved, setSaved] = useState(false);

  const { data } = useQuery({
    queryKey: ['hotel-settings'],
    queryFn: async () => (await apiClient.get('/hotel-settings')).data,
  });

  useEffect(() => {
    if (data) setForm(data);
  }, [data]);

  const saveMutation = useMutation({
    mutationFn: async () => apiClient.put('/hotel-settings', form),
    onSuccess: () => setSaved(true),
  });

  if (!form) return null;

  return (
    <Box>
      <PageHeader
        title={t('nav.settings')}
        actions={
          <Button variant="contained" startIcon={<Save size={18} />} onClick={() => saveMutation.mutate()} disabled={saveMutation.isPending}>
            {t('common.save')}
          </Button>
        }
      />

      {saved && (
        <Alert severity="success" onClose={() => setSaved(false)} sx={{ mb: 2 }}>
          Settings saved successfully.
        </Alert>
      )}

      <Card>
        <CardContent>
          <Grid container spacing={2.5}>
            <Grid size={{ xs: 12, md: 6 }}>
              <TextField fullWidth label="Hotel Name" value={form.hotelName} onChange={(e) => setForm({ ...form, hotelName: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 6 }}>
              <TextField fullWidth label="Email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 6 }}>
              <TextField fullWidth label="Phone" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 6 }}>
              <TextField fullWidth label="Address" value={form.address} onChange={(e) => setForm({ ...form, address: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 4 }}>
              <TextField fullWidth label="Currency Code" value={form.currencyCode} onChange={(e) => setForm({ ...form, currencyCode: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 4 }}>
              <TextField fullWidth label="Currency Symbol" value={form.currencySymbol} onChange={(e) => setForm({ ...form, currencySymbol: e.target.value })} />
            </Grid>
            <Grid size={{ xs: 12, md: 4 }}>
              <TextField fullWidth type="number" label="Tax Rate (%)" value={form.taxRatePercentage} onChange={(e) => setForm({ ...form, taxRatePercentage: Number(e.target.value) })} />
            </Grid>
            <Grid size={{ xs: 12 }}>
              <FormControlLabel
                control={<Switch checked={form.autoCreateHousekeepingOnCheckOut} onChange={(e) => setForm({ ...form, autoCreateHousekeepingOnCheckOut: e.target.checked })} />}
                label="Automatically create Housekeeping Task on Check-Out"
              />
            </Grid>
          </Grid>
        </CardContent>
      </Card>
    </Box>
  );
};

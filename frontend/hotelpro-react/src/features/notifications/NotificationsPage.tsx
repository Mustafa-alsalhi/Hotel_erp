import React from 'react';
import { Box, Button, Card, CardContent, Chip, List, ListItem, ListItemText, Typography } from '@mui/material';
import { CheckCheck } from 'lucide-react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { PageHeader } from '../../components/common/PageHeader';

export const NotificationsPage: React.FC = () => {
  const { t } = useTranslation();
  const qc = useQueryClient();

  const { data } = useQuery({
    queryKey: ['notifications-list'],
    queryFn: async () => (await apiClient.get('/notifications', { params: { pageSize: 50 } })).data,
  });

  const markReadMutation = useMutation({
    mutationFn: async (id: number) => apiClient.post(`/notifications/${id}/read`),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['notifications-list'] });
      qc.invalidateQueries({ queryKey: ['notifications-unread'] });
    },
  });

  const markAllMutation = useMutation({
    mutationFn: async () => apiClient.post('/notifications/read-all'),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['notifications-list'] });
      qc.invalidateQueries({ queryKey: ['notifications-unread'] });
    },
  });

  const items: any[] = data?.items ?? [];

  return (
    <Box>
      <PageHeader
        title={t('nav.notifications')}
        actions={
          <Button variant="outlined" startIcon={<CheckCheck size={16} />} onClick={() => markAllMutation.mutate()}>
            Mark All Read
          </Button>
        }
      />

      <Card>
        <CardContent>
          <List>
            {items.length === 0 ? (
              <Typography color="text.secondary" align="center" sx={{ py: 4 }}>
                {t('common.noData')}
              </Typography>
            ) : (
              items.map((n) => (
                <ListItem
                  key={n.id}
                  divider
                  secondaryAction={
                    !n.isRead ? (
                      <Button size="small" onClick={() => markReadMutation.mutate(n.id)}>
                        Mark Read
                      </Button>
                    ) : (
                      <Chip label="Read" size="small" />
                    )
                  }
                >
                  <ListItemText
                    primary={<Typography sx={{ fontWeight: n.isRead ? 500 : 700 }}>{n.title}</Typography>}
                    secondary={`${n.message} • ${new Date(n.createdAt).toLocaleString()}`}
                  />
                </ListItem>
              ))
            )}
          </List>
        </CardContent>
      </Card>
    </Box>
  );
};

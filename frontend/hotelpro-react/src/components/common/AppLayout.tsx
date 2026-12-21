import React, { useState } from 'react';
import {
  AppBar,
  Avatar,
  Badge,
  Box,
  Divider,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  Menu,
  MenuItem,
  Toolbar,
  Tooltip,
  Typography,
  useMediaQuery,
  useTheme,
} from '@mui/material';
import {
  LayoutDashboard,
  CalendarCheck,
  CalendarDays,
  BedDouble,
  Users,
  DoorOpen,
  ConciergeBell,
  Sparkles,
  Wrench,
  Receipt,
  Wallet,
  UserCog,
  Package,
  BarChart3,
  ShieldCheck,
  Settings,
  Bell,
  Languages,
  LogOut,
  Menu as MenuIcon,
} from 'lucide-react';
import { Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useQuery } from '@tanstack/react-query';
import { useAuthStore } from '../../store/authStore';
import { useUiStore } from '../../store/uiStore';
import { apiClient } from '../../api/axiosClient';

const DRAWER_WIDTH = 260;

interface NavItem {
  labelKey: string;
  path: string;
  icon: React.ReactNode;
  permission?: string;
}

const NAV_ITEMS: NavItem[] = [
  { labelKey: 'nav.dashboard', path: '/', icon: <LayoutDashboard size={19} />, permission: 'Dashboard.View' },
  { labelKey: 'nav.reservations', path: '/reservations', icon: <CalendarCheck size={19} />, permission: 'Reservations.View' },
  { labelKey: 'nav.calendar', path: '/calendar', icon: <CalendarDays size={19} />, permission: 'Reservations.View' },
  { labelKey: 'nav.rooms', path: '/rooms', icon: <BedDouble size={19} />, permission: 'Rooms.View' },
  { labelKey: 'nav.guests', path: '/guests', icon: <Users size={19} />, permission: 'Guests.View' },
  { labelKey: 'nav.frontDesk', path: '/front-desk', icon: <DoorOpen size={19} />, permission: 'Reservations.CheckIn' },
  { labelKey: 'nav.guestServices', path: '/guest-services', icon: <ConciergeBell size={19} />, permission: 'GuestServices.View' },
  { labelKey: 'nav.housekeeping', path: '/housekeeping', icon: <Sparkles size={19} />, permission: 'Housekeeping.View' },
  { labelKey: 'nav.maintenance', path: '/maintenance', icon: <Wrench size={19} />, permission: 'Maintenance.View' },
  { labelKey: 'nav.billing', path: '/billing', icon: <Receipt size={19} />, permission: 'Invoices.View' },
  { labelKey: 'nav.finance', path: '/finance', icon: <Wallet size={19} />, permission: 'Expenses.View' },
  { labelKey: 'nav.employees', path: '/hr', icon: <UserCog size={19} />, permission: 'Employees.View' },
  { labelKey: 'nav.inventory', path: '/inventory', icon: <Package size={19} />, permission: 'Inventory.View' },
  { labelKey: 'nav.reports', path: '/reports', icon: <BarChart3 size={19} />, permission: 'Reports.ViewReports' },
  { labelKey: 'nav.users', path: '/users', icon: <ShieldCheck size={19} />, permission: 'Users.View' },
  { labelKey: 'nav.settings', path: '/settings', icon: <Settings size={19} />, permission: 'Settings.View' },
];

export const AppLayout: React.FC = () => {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down('md'));
  const [mobileOpen, setMobileOpen] = useState(false);
  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);

  const { user, clearAuth, hasPermission, refreshToken } = useAuthStore();
  const { language, setLanguage } = useUiStore();

  const { data: unreadCount = 0 } = useQuery({
    queryKey: ['notifications-unread'],
    queryFn: async () => {
      const res = await apiClient.get<number>('/notifications/unread-count');
      return res.data;
    },
    refetchInterval: 30000,
  });

  const handleToggleLanguage = () => {
    const next = language === 'en' ? 'ar' : 'en';
    setLanguage(next);
    i18n.changeLanguage(next);
  };

  const handleLogout = async () => {
    try {
      await apiClient.post('/auth/logout', { refreshToken });
    } catch {
      // ignore
    } finally {
      clearAuth();
      navigate('/login');
    }
  };

  const visibleNavItems = NAV_ITEMS.filter((item) => !item.permission || hasPermission(item.permission));

  const drawerContent = (
    <Box sx={{ height: '100%', display: 'flex', flexDirection: 'column', bgcolor: '#0F2540', color: '#FFFFFF' }}>
      <Box sx={{ p: 2.5, display: 'flex', alignItems: 'center', gap: 1.5 }}>
        <Box
          sx={{
            width: 38,
            height: 38,
            borderRadius: 2,
            bgcolor: '#C9A227',
            color: '#0F2540',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            fontWeight: 800,
            fontSize: '1.1rem',
          }}
        >
          HP
        </Box>
        <Box>
          <Typography variant="subtitle1" sx={{ fontWeight: 800, lineHeight: 1.2, color: '#FFFFFF' }}>
            {t('appName')}
          </Typography>
          <Typography variant="caption" sx={{ color: '#C9A227', fontWeight: 500 }}>
            {t('appSubtitle')}
          </Typography>
        </Box>
      </Box>
      <Divider sx={{ borderColor: 'rgba(255,255,255,0.1)' }} />
      <List sx={{ flex: 1, overflowY: 'auto', px: 1.5, py: 1 }}>
        {visibleNavItems.map((item) => {
          const active = location.pathname === item.path;
          return (
            <ListItemButton
              key={item.path}
              onClick={() => {
                navigate(item.path);
                if (isMobile) setMobileOpen(false);
              }}
              sx={{
                borderRadius: 2,
                mb: 0.5,
                bgcolor: active ? 'rgba(201, 162, 39, 0.18)' : 'transparent',
                color: active ? '#C9A227' : 'rgba(255,255,255,0.82)',
                '&:hover': { bgcolor: 'rgba(255,255,255,0.08)' },
              }}
            >
              <ListItemIcon sx={{ color: 'inherit', minWidth: 36 }}>{item.icon}</ListItemIcon>
              <ListItemText primary={t(item.labelKey)} slotProps={{ primary: { sx: { fontSize: '0.88rem', fontWeight: active ? 700 : 500 } } }} />
            </ListItemButton>
          );
        })}
      </List>
    </Box>
  );

  return (
    <Box sx={{ display: 'flex', minHeight: '100vh', bgcolor: 'background.default' }}>
      <Box component="nav" sx={{ width: { md: DRAWER_WIDTH }, flexShrink: { md: 0 } }}>
        <Drawer
          variant={isMobile ? 'temporary' : 'permanent'}
          open={isMobile ? mobileOpen : true}
          onClose={() => setMobileOpen(false)}
          sx={{
            '& .MuiDrawer-paper': {
              width: DRAWER_WIDTH,
              boxSizing: 'border-box',
              border: 'none',
            },
          }}
        >
          {drawerContent}
        </Drawer>
      </Box>

      <Box sx={{ flex: 1, display: 'flex', flexDirection: 'column', minWidth: 0 }}>
        <AppBar position="sticky" color="inherit" elevation={0} sx={{ borderBottom: '1px solid #E6EBF2', bgcolor: '#FFFFFF' }}>
          <Toolbar sx={{ justifyContent: 'space-between' }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              {isMobile && (
                <IconButton onClick={() => setMobileOpen(true)}>
                  <MenuIcon size={20} />
                </IconButton>
              )}
              <Typography variant="subtitle1" color="primary.main" sx={{ fontWeight: 700 }}>
                {t(visibleNavItems.find((n) => n.path === location.pathname)?.labelKey ?? 'nav.dashboard')}
              </Typography>
            </Box>

            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <Tooltip title={t('common.language')}>
                <IconButton onClick={handleToggleLanguage} size="small" sx={{ border: '1px solid #E6EBF2', px: 1.5, borderRadius: 2, gap: 0.75 }}>
                  <Languages size={18} />
                  <Typography variant="caption" sx={{ fontWeight: 700 }}>
                    {language === 'en' ? 'العربية' : 'EN'}
                  </Typography>
                </IconButton>
              </Tooltip>

              <Tooltip title={t('nav.notifications')}>
                <IconButton onClick={() => navigate('/notifications')}>
                  <Badge badgeContent={unreadCount} color="error">
                    <Bell size={20} />
                  </Badge>
                </IconButton>
              </Tooltip>

              <IconButton onClick={(e) => setAnchorEl(e.currentTarget)} sx={{ gap: 1, borderRadius: 2 }}>
                <Avatar sx={{ width: 32, height: 32, bgcolor: '#0F2540', color: '#C9A227', fontSize: '0.85rem', fontWeight: 700 }}>
                  {user?.fullName?.[0] ?? 'U'}
                </Avatar>
                <Box sx={{ display: { xs: 'none', sm: 'block' }, textAlign: 'start' }}>
                  <Typography variant="body2" sx={{ fontWeight: 600, lineHeight: 1.2 }}>
                    {user?.fullName}
                  </Typography>
                  <Typography variant="caption" color="text.secondary">
                    {user?.roles?.[0]}
                  </Typography>
                </Box>
              </IconButton>

              <Menu anchorEl={anchorEl} open={Boolean(anchorEl)} onClose={() => setAnchorEl(null)}>
                <MenuItem disabled>{user?.email}</MenuItem>
                <Divider />
                <MenuItem onClick={handleLogout} sx={{ color: 'error.main', gap: 1 }}>
                  <LogOut size={16} />
                  {t('common.logout')}
                </MenuItem>
              </Menu>
            </Box>
          </Toolbar>
        </AppBar>

        <Box component="main" sx={{ flex: 1, p: { xs: 2, md: 3 } }}>
          <Outlet />
        </Box>
      </Box>
    </Box>
  );
};

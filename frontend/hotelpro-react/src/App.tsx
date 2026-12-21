import React, { Suspense, useEffect, useMemo } from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { CircularProgress, CssBaseline, ThemeProvider, Box } from '@mui/material';
import { CacheProvider } from '@emotion/react';
import createCache from '@emotion/cache';
import { prefixer } from 'stylis';
import rtlPlugin from 'stylis-plugin-rtl';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { createHotelProTheme } from './theme/hotelProTheme';
import { useUiStore } from './store/uiStore';
import { useAuthStore } from './store/authStore';
import { AppLayout } from './components/common/AppLayout';
import { LoginPage } from './features/auth/LoginPage';
import './i18n/i18n';

const DashboardPage = React.lazy(() => import('./features/dashboard/DashboardPage').then((m) => ({ default: m.DashboardPage })));
const RoomsPage = React.lazy(() => import('./features/rooms/RoomsPage').then((m) => ({ default: m.RoomsPage })));
const GuestsPage = React.lazy(() => import('./features/guests/GuestsPage').then((m) => ({ default: m.GuestsPage })));
const ReservationsPage = React.lazy(() => import('./features/reservations/ReservationsPage').then((m) => ({ default: m.ReservationsPage })));
const BookingCalendarPage = React.lazy(() => import('./features/calendar/BookingCalendarPage').then((m) => ({ default: m.BookingCalendarPage })));
const FrontDeskPage = React.lazy(() => import('./features/frontdesk/FrontDeskPage').then((m) => ({ default: m.FrontDeskPage })));
const GuestServicesPage = React.lazy(() => import('./features/services/GuestServicesPage').then((m) => ({ default: m.GuestServicesPage })));
const HousekeepingPage = React.lazy(() => import('./features/housekeeping/HousekeepingPage').then((m) => ({ default: m.HousekeepingPage })));
const MaintenancePage = React.lazy(() => import('./features/maintenance/MaintenancePage').then((m) => ({ default: m.MaintenancePage })));
const BillingPage = React.lazy(() => import('./features/billing/BillingPage').then((m) => ({ default: m.BillingPage })));
const FinancePage = React.lazy(() => import('./features/finance/FinancePage').then((m) => ({ default: m.FinancePage })));
const HrPage = React.lazy(() => import('./features/hr/HrPage').then((m) => ({ default: m.HrPage })));
const InventoryPage = React.lazy(() => import('./features/inventory/InventoryPage').then((m) => ({ default: m.InventoryPage })));
const ReportsPage = React.lazy(() => import('./features/reports/ReportsPage').then((m) => ({ default: m.ReportsPage })));
const UsersPage = React.lazy(() => import('./features/users/UsersPage').then((m) => ({ default: m.UsersPage })));
const SettingsPage = React.lazy(() => import('./features/settings/SettingsPage').then((m) => ({ default: m.SettingsPage })));
const NotificationsPage = React.lazy(() => import('./features/notifications/NotificationsPage').then((m) => ({ default: m.NotificationsPage })));

const rtlCache = createCache({
  key: 'muirtl',
  stylisPlugins: [prefixer, rtlPlugin],
});

const ltrCache = createCache({
  key: 'muiltr',
});

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
    },
  },
});

const ProtectedRoute: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  return isAuthenticated ? <>{children}</> : <Navigate to="/login" replace />;
};

export function App() {
  const { language, direction } = useUiStore();
  const { i18n } = useTranslation();

  useEffect(() => {
    document.documentElement.dir = direction;
    document.documentElement.lang = language;
    if (i18n.language !== language) {
      i18n.changeLanguage(language);
    }
  }, [language, direction, i18n]);

  const theme = useMemo(() => createHotelProTheme(direction), [direction]);

  return (
    <QueryClientProvider client={queryClient}>
      <CacheProvider key={direction} value={direction === 'rtl' ? rtlCache : ltrCache}>
        <ThemeProvider theme={theme}>
          <CssBaseline />
        <BrowserRouter>
          <Suspense
            fallback={
              <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', minHeight: '100vh' }}>
                <CircularProgress />
              </Box>
            }
          >
            <Routes>
              <Route path="/login" element={<LoginPage />} />
              <Route
                element={
                  <ProtectedRoute>
                    <AppLayout />
                  </ProtectedRoute>
                }
              >
                <Route path="/" element={<DashboardPage />} />
                <Route path="/reservations" element={<ReservationsPage />} />
                <Route path="/calendar" element={<BookingCalendarPage />} />
                <Route path="/rooms" element={<RoomsPage />} />
                <Route path="/guests" element={<GuestsPage />} />
                <Route path="/front-desk" element={<FrontDeskPage />} />
                <Route path="/guest-services" element={<GuestServicesPage />} />
                <Route path="/housekeeping" element={<HousekeepingPage />} />
                <Route path="/maintenance" element={<MaintenancePage />} />
                <Route path="/billing" element={<BillingPage />} />
                <Route path="/finance" element={<FinancePage />} />
                <Route path="/hr" element={<HrPage />} />
                <Route path="/inventory" element={<InventoryPage />} />
                <Route path="/reports" element={<ReportsPage />} />
                <Route path="/users" element={<UsersPage />} />
                <Route path="/settings" element={<SettingsPage />} />
                <Route path="/notifications" element={<NotificationsPage />} />
              </Route>
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          </Suspense>
        </BrowserRouter>
        </ThemeProvider>
      </CacheProvider>
    </QueryClientProvider>
  );
}

export default App;

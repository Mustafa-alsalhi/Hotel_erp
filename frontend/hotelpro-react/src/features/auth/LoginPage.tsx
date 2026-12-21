import React, { useState } from 'react';
import {
  Alert,
  Box,
  Button,
  Card,
  CardContent,
  Checkbox,
  FormControlLabel,
  IconButton,
  InputAdornment,
  MenuItem,
  TextField,
  Typography,
} from '@mui/material';
import { Eye, EyeOff, Languages, Lock, Mail } from 'lucide-react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { apiClient } from '../../api/axiosClient';
import { useAuthStore } from '../../store/authStore';
import { useUiStore } from '../../store/uiStore';

const loginSchema = z.object({
  email: z.string().email(),
  password: z.string().min(6),
});

type LoginFormValues = z.infer<typeof loginSchema>;

const DEMO_ACCOUNTS = [
  { label: 'SuperAdmin', email: 'superadmin@hotelpro.com' },
  { label: 'HotelManager', email: 'manager@hotelpro.com' },
  { label: 'Receptionist', email: 'reception@hotelpro.com' },
  { label: 'Accountant', email: 'accountant@hotelpro.com' },
  { label: 'HK Supervisor', email: 'hk.supervisor@hotelpro.com' },
  { label: 'Maint. Manager', email: 'maint.manager@hotelpro.com' },
];

export const LoginPage: React.FC = () => {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const setAuth = useAuthStore((s) => s.setAuth);
  const { language, setLanguage } = useUiStore();
  const [showPassword, setShowPassword] = useState(false);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [rememberMe, setRememberMe] = useState(true);

  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '' },
  });

  const onSubmit = async (values: LoginFormValues) => {
    setErrorMsg(null);
    try {
      const res = await apiClient.post('/auth/login', values);
      const { accessToken, refreshToken, user } = res.data;
      setAuth(accessToken, refreshToken, user);
      navigate('/');
    } catch (err: any) {
      setErrorMsg(err.response?.data?.detail || t('auth.invalidCredentials'));
    }
  };

  const toggleLang = () => {
    const next = language === 'en' ? 'ar' : 'en';
    setLanguage(next);
    i18n.changeLanguage(next);
  };

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        bgcolor: '#0F2540',
        p: 2,
        position: 'relative',
      }}
    >
      <IconButton
        onClick={toggleLang}
        sx={{ position: 'absolute', top: 20, insetInlineEnd: 20, color: '#FFFFFF', border: '1px solid rgba(255,255,255,0.2)', borderRadius: 2, px: 1.5, gap: 1 }}
      >
        <Languages size={18} />
        <Typography variant="caption" sx={{ fontWeight: 700 }}>
          {language === 'en' ? 'العربية' : 'EN'}
        </Typography>
      </IconButton>

      <Card sx={{ maxWidth: 440, width: '100%', borderRadius: 3, p: 1.5 }}>
        <CardContent>
          <Box sx={{ textAlign: 'center', mb: 3 }}>
            <Box
              sx={{
                width: 56,
                height: 56,
                borderRadius: 2.5,
                bgcolor: '#0F2540',
                color: '#C9A227',
                display: 'inline-flex',
                alignItems: 'center',
                justifyContent: 'center',
                fontWeight: 800,
                fontSize: '1.5rem',
                mb: 1.5,
                border: '2px solid #C9A227',
              }}
            >
              HP
            </Box>
            <Typography variant="h5" color="primary.main" sx={{ fontWeight: 800 }}>
              {t('auth.welcome')}
            </Typography>
            <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
              {t('auth.signInSubtitle')}
            </Typography>
          </Box>

          {errorMsg && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {errorMsg}
            </Alert>
          )}

          <Box component="form" onSubmit={handleSubmit(onSubmit)} noValidate>
            <TextField
              fullWidth
              label={t('auth.email')}
              margin="normal"
              {...register('email')}
              error={!!errors.email}
              helperText={errors.email?.message}
              slotProps={{
                input: {
                  startAdornment: (
                    <InputAdornment position="start">
                      <Mail size={18} />
                    </InputAdornment>
                  ),
                },
              }}
            />

            <TextField
              fullWidth
              label={t('auth.password')}
              type={showPassword ? 'text' : 'password'}
              margin="normal"
              {...register('password')}
              error={!!errors.password}
              helperText={errors.password?.message}
              slotProps={{
                input: {
                  startAdornment: (
                    <InputAdornment position="start">
                      <Lock size={18} />
                    </InputAdornment>
                  ),
                  endAdornment: (
                    <InputAdornment position="end">
                      <IconButton onClick={() => setShowPassword((s) => !s)} edge="end" size="small">
                        {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                      </IconButton>
                    </InputAdornment>
                  ),
                },
              }}
            />

            <FormControlLabel
              control={<Checkbox checked={rememberMe} onChange={(e) => setRememberMe(e.target.checked)} />}
              label={t('auth.rememberMe')}
              sx={{ mt: 1 }}
            />

            <Button
              type="submit"
              fullWidth
              variant="contained"
              size="large"
              disabled={isSubmitting}
              sx={{ mt: 2, py: 1.3, bgcolor: '#0F2540', '&:hover': { bgcolor: '#1E3A5F' } }}
            >
              {isSubmitting ? t('auth.signingIn') : t('auth.signIn')}
            </Button>

            {import.meta.env.DEV && (
              <TextField
                select
                fullWidth
                size="small"
                label={t('auth.demoAccounts')}
                defaultValue=""
                sx={{ mt: 3 }}
                onChange={(e) => {
                  if (e.target.value) {
                    setValue('email', e.target.value, { shouldValidate: true });
                    setValue('password', 'HotelPro@2026!', { shouldValidate: true });
                  }
                }}
              >
                {DEMO_ACCOUNTS.map((acc) => (
                  <MenuItem key={acc.email} value={acc.email}>
                    {acc.label} ({acc.email})
                  </MenuItem>
                ))}
              </TextField>
            )}
          </Box>
        </CardContent>
      </Card>
    </Box>
  );
};

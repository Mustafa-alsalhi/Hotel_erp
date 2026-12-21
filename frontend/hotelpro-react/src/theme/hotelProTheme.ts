import { createTheme } from '@mui/material/styles';

export const createHotelProTheme = (direction: 'ltr' | 'rtl') =>
  createTheme({
    direction,
    palette: {
      primary: {
        main: '#0F2540',
        light: '#1E3A5F',
        dark: '#081629',
        contrastText: '#FFFFFF',
      },
      secondary: {
        main: '#C9A227',
        light: '#DDBB4D',
        dark: '#9F7E17',
        contrastText: '#0F2540',
      },
      background: {
        default: '#F4F6F9',
        paper: '#FFFFFF',
      },
      text: {
        primary: '#0F2540',
        secondary: '#526071',
      },
    },
    typography: {
      fontFamily:
        direction === 'rtl'
          ? '"Cairo", "Tajawal", "Segoe UI", Roboto, sans-serif'
          : '"Inter", "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
      h4: { fontWeight: 700 },
      h5: { fontWeight: 700 },
      h6: { fontWeight: 600 },
    },
    shape: {
      borderRadius: 10,
    },
    components: {
      MuiButton: {
        styleOverrides: {
          root: {
            textTransform: 'none',
            fontWeight: 600,
          },
        },
      },
      MuiCard: {
        styleOverrides: {
          root: {
            boxShadow: '0 2px 10px rgba(15, 37, 64, 0.06)',
            border: '1px solid #E6EBF2',
          },
        },
      },
    },
  });

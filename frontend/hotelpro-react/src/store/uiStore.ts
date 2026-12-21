import { create } from 'zustand';
import { persist } from 'zustand/middleware';

interface UiState {
  language: 'en' | 'ar';
  direction: 'ltr' | 'rtl';
  sidebarOpen: boolean;
  setLanguage: (lang: 'en' | 'ar') => void;
  toggleSidebar: () => void;
}

export const useUiStore = create<UiState>()(
  persist(
    (set) => ({
      language: 'en',
      direction: 'ltr',
      sidebarOpen: true,
      setLanguage: (lang) =>
        set({
          language: lang,
          direction: lang === 'ar' ? 'rtl' : 'ltr',
        }),
      toggleSidebar: () => set((s) => ({ sidebarOpen: !s.sidebarOpen })),
    }),
    {
      name: 'hotelpro-ui',
    }
  )
);

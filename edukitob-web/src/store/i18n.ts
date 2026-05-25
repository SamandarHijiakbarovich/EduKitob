import { create } from "zustand";
import { getMessage, type Locale } from "@/locales/messages";

interface I18nState {
  locale: Locale;
  init: () => void;
  setLocale: (locale: Locale) => void;
  t: (key: string, params?: Record<string, string | number>) => string;
}

const STORAGE_KEY = "edukitob_locale";

function detectInitialLocale(): Locale {
  if (typeof window === "undefined") return "uz";
  const stored = localStorage.getItem(STORAGE_KEY) as Locale | null;
  if (stored && ["uz", "ru", "en"].includes(stored)) return stored;
  // Brauzerdan aniqlash
  const browserLang = navigator.language.toLowerCase();
  if (browserLang.startsWith("ru")) return "ru";
  if (browserLang.startsWith("en")) return "en";
  return "uz";
}

export const useI18n = create<I18nState>((set, get) => ({
  locale: "uz",

  init: () => {
    const locale = detectInitialLocale();
    set({ locale });
    if (typeof document !== "undefined") {
      document.documentElement.lang = locale;
    }
  },

  setLocale: (locale) => {
    if (typeof window !== "undefined") {
      localStorage.setItem(STORAGE_KEY, locale);
      document.documentElement.lang = locale;
    }
    set({ locale });
  },

  t: (key, params) => getMessage(get().locale, key, params),
}));

/**
 * Convenience hook — har bir component'da to'g'ridan-to'g'ri:
 *   const t = useT();
 *   <h1>{t("home.heroTitle1")}</h1>
 */
export function useT() {
  return useI18n((s) => s.t);
}

"use client";

import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useState, useEffect } from "react";
import { useAuthStore } from "@/store/auth";
import { useI18n } from "@/store/i18n";

export function QueryProvider({ children }: { children: React.ReactNode }) {
  const [client] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: {
            staleTime: 60 * 1000,
            refetchOnWindowFocus: false,
            retry: 1,
          },
        },
      }),
  );

  const init = useAuthStore((s) => s.init);
  const initI18n = useI18n((s) => s.init);
  useEffect(() => {
    init();
    initI18n();
  }, [init, initI18n]);

  return <QueryClientProvider client={client}>{children}</QueryClientProvider>;
}

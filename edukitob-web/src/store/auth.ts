import { create } from "zustand";
import { authApi, tokenStorage } from "@/lib/api";
import type { User } from "@/types";

interface AuthState {
  user: User | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  init: () => void;
  setUser: (user: User | null) => void;
  logout: () => Promise<void>;
}

export const useAuthStore = create<AuthState>((set) => ({
  user: null,
  isAuthenticated: false,
  isLoading: true,

  init: () => {
    const user = tokenStorage.getUser() as User | null;
    const token = tokenStorage.get();
    set({
      user,
      isAuthenticated: !!user && !!token,
      isLoading: false,
    });
  },

  setUser: (user) => set({ user, isAuthenticated: !!user }),

  logout: async () => {
    await authApi.logout();
    set({ user: null, isAuthenticated: false });
  },
}));

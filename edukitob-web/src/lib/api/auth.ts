import { apiClient, tokenStorage } from "./client";
import type { AuthResponse, User } from "@/types";

export const authApi = {
  async login(phone: string, password: string): Promise<AuthResponse> {
    const { data } = await apiClient.post<AuthResponse>("/auth/login", {
      phone,
      password,
    });
    tokenStorage.set(data.accessToken);
    tokenStorage.setRefresh(data.refreshToken);
    tokenStorage.setUser(data.user);
    return data;
  },

  async register(payload: {
    fullName: string;
    phone: string;
    password: string;
    role?: "Mijoz" | "Repetitor";
    regionId?: string;
  }): Promise<AuthResponse> {
    const { data } = await apiClient.post<AuthResponse>("/auth/register", payload);
    tokenStorage.set(data.accessToken);
    tokenStorage.setRefresh(data.refreshToken);
    tokenStorage.setUser(data.user);
    return data;
  },

  async logout() {
    try {
      await apiClient.post("/auth/logout");
    } catch {}
    tokenStorage.clear();
  },

  async me(): Promise<User> {
    const { data } = await apiClient.get<User>("/users/me");
    return data;
  },

  getCurrentUser(): User | null {
    return tokenStorage.getUser();
  },

  isAuthenticated(): boolean {
    return !!tokenStorage.get();
  },
};

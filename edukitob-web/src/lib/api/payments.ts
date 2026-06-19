import { apiClient, API_BASE_URL, tokenStorage } from "./client";

export type PaymentProvider = "click" | "payme" | "cash" | "card";

export interface PaymentMethodsInfo {
  card: {
    enabled: boolean;
    cardNumber: string | null;
    cardHolder: string | null;
    bank: string | null;
  };
  cashEnabled: boolean;
  clickEnabled: boolean;
  paymeEnabled: boolean;
}

export const paymentsApi = {
  /**
   * Mavjud to'lov usullari va karta rekvizitlari
   */
  async getMethods() {
    const { data } = await apiClient.get<PaymentMethodsInfo>("/payments/methods");
    return data;
  },

  /**
   * Naqd to'lovni tanlash (yetkazib berishda)
   */
  async chooseCash(orderId: string) {
    const { data } = await apiClient.post<{ message: string }>(
      `/payments/${orderId}/cash`,
    );
    return data;
  },

  /**
   * Karta o'tkazmasi chekini (skrinshot) yuklash
   */
  async uploadReceipt(file: File): Promise<{ url: string }> {
    const form = new FormData();
    form.append("file", file);
    const token = tokenStorage.get();
    const res = await fetch(`${API_BASE_URL}/api/files/upload/receipt`, {
      method: "POST",
      body: form,
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({}));
      throw new Error(err?.error || "Chek yuklab bo'lmadi");
    }
    return res.json();
  },

  /**
   * Yuklangan chek URL'ini buyurtmaga biriktirish (admin tasdig'iga qoldiriladi)
   */
  async submitReceipt(orderId: string, receiptUrl: string) {
    const { data } = await apiClient.post<{ message: string; paymentStatus: string }>(
      `/payments/${orderId}/submit-receipt`,
      { receiptUrl },
    );
    return data;
  },

  /**
   * To'lovni tasdiqlash (Admin/Diller)
   */
  async confirm(orderId: string) {
    const { data } = await apiClient.post<{
      message: string;
      paymentStatus: string;
      orderStatus: string;
    }>(`/payments/${orderId}/confirm`);
    return data;
  },

  /**
   * Buyurtma uchun to'lov URL'ini yaratadi (Click yoki Payme)
   */
  async createLink(orderId: string, provider: PaymentProvider) {
    const { data } = await apiClient.post<{
      url: string;
      orderNumber: string;
      amount: number;
    }>("/payments/create-link", { orderId, provider });
    return data;
  },
};

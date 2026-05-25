import { apiClient } from "./client";

export type PaymentProvider = "click" | "payme" | "cash";

export const paymentsApi = {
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

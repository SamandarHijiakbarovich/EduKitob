import { apiClient } from "./client";

export interface DeliveryQuote {
  provider: "EMU" | "BTS" | "UzPost" | "Yandex" | "Own";
  displayName: string;
  price: number;
  estimatedDays: number;
  description?: string;
}

export const deliveryApi = {
  async getQuotes(fromRegionId: string, toRegionId: string, weight = 1): Promise<DeliveryQuote[]> {
    const { data } = await apiClient.post<DeliveryQuote[]>("/delivery/quote", {
      fromRegionId,
      toRegionId,
      weight,
    });
    return data;
  },

  async track(trackingNumber: string) {
    const { data } = await apiClient.get(`/delivery/track/${trackingNumber}`);
    return data;
  },
};

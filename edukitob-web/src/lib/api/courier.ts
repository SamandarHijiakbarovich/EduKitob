import { apiClient } from "./client";

export interface TrackingHistoryItem {
  oldStatus: string;
  newStatus: string;
  comment?: string;
  createdAt: string;
}

export interface TrackingInfo {
  id: string;
  orderNumber: string;
  status: string;
  statusLabel: string;
  trackingNumber?: string | null;
  deliveryAddress: string;
  createdAt: string;
  deliveredAt?: string | null;
  liveStatus?: {
    raw: string;
    mapped: string;
    lastUpdate: string;
    statusComment?: string | null;
  } | null;
  history: TrackingHistoryItem[];
}

export const courierApi = {
  async track(orderId: string): Promise<TrackingInfo> {
    const { data } = await apiClient.get<TrackingInfo>(`/courier/track/${orderId}`);
    return data;
  },

  async dispatch(orderId: string) {
    const { data } = await apiClient.post(`/courier/dispatch/${orderId}`);
    return data;
  },
};

import { apiClient } from "./client";
import type { Order, OrderListItem, PagedResult } from "@/types";

export interface CreateOrderPayload {
  items: { bookId: string; quantity: number }[];
  deliveryAddress: string;
  addressId?: string;
  dillerId?: string;
  note?: string;
}

export const ordersApi = {
  async create(payload: CreateOrderPayload): Promise<Order> {
    const { data } = await apiClient.post<Order>("/orders", payload);
    return data;
  },

  async my(page = 1, pageSize = 20): Promise<PagedResult<OrderListItem>> {
    const { data } = await apiClient.get<PagedResult<OrderListItem>>(
      `/orders/my?page=${page}&pageSize=${pageSize}`,
    );
    return data;
  },

  async getById(id: string): Promise<Order> {
    const { data } = await apiClient.get<Order>(`/orders/${id}`);
    return data;
  },

  async cancel(id: string, reason: string) {
    return apiClient.post(`/orders/${id}/cancel`, { reason });
  },
};

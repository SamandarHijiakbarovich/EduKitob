import { apiClient } from "./client";
import type { Cart } from "@/types";

export const cartApi = {
  async get(): Promise<Cart> {
    const { data } = await apiClient.get<Cart>("/cart");
    return data;
  },

  async add(bookId: string, quantity = 1) {
    return apiClient.post("/cart/add", { bookId, quantity });
  },

  async removeItem(itemId: string) {
    return apiClient.delete(`/cart/item/${itemId}`);
  },

  async clear() {
    return apiClient.delete("/cart/clear");
  },
};

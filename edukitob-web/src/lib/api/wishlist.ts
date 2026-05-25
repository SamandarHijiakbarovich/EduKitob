import { apiClient } from "./client";
import type { BookListItem } from "@/types";

export interface WishlistItem {
  id: string;
  bookId: string;
  book: BookListItem;
  createdAt: string;
}

export const wishlistApi = {
  async getMy(): Promise<{ items: WishlistItem[]; totalCount: number }> {
    const { data } = await apiClient.get("/wishlist");
    return data;
  },

  async toggle(bookId: string): Promise<{ isFavorite: boolean; message: string }> {
    const { data } = await apiClient.post(`/wishlist/toggle/${bookId}`);
    return data;
  },

  async check(bookId: string): Promise<{ isFavorite: boolean }> {
    const { data } = await apiClient.get(`/wishlist/check/${bookId}`);
    return data;
  },

  async count(): Promise<{ count: number }> {
    const { data } = await apiClient.get("/wishlist/count");
    return data;
  },
};

export const recommendationsApi = {
  async related(bookId: string, count = 6): Promise<BookListItem[]> {
    const { data } = await apiClient.get(`/recommendations/related/${bookId}?count=${count}`);
    return data;
  },

  async recentlyViewed(count = 8): Promise<BookListItem[]> {
    const { data } = await apiClient.get(`/recommendations/recently-viewed?count=${count}`);
    return data;
  },

  async trackView(bookId: string): Promise<void> {
    try {
      await apiClient.post(`/recommendations/track-view/${bookId}`);
    } catch {}
  },
};

export const promoApi = {
  async validate(code: string, orderAmount: number, deliveryFee?: number) {
    const { data } = await apiClient.post("/promocodes/validate", {
      code,
      orderAmount,
      deliveryFee,
    });
    return data;
  },
};

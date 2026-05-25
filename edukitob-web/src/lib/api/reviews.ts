import { apiClient } from "./client";

export interface Review {
  id: string;
  rating: number;
  comment?: string | null;
  createdAt: string;
  userName: string;
}

export interface ReviewListResult {
  items: Review[];
  averageRating: number;
  count: number;
}

export const reviewsApi = {
  async getByBook(bookId: string): Promise<ReviewListResult> {
    const { data } = await apiClient.get<ReviewListResult>(`/reviews/book/${bookId}`);
    return data;
  },

  async create(bookId: string, rating: number, comment?: string) {
    const { data } = await apiClient.post(`/reviews`, { bookId, rating, comment });
    return data;
  },

  async delete(id: string) {
    return apiClient.delete(`/reviews/${id}`);
  },
};

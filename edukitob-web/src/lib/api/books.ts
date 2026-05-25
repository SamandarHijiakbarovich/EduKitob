import { apiClient } from "./client";
import type {
  Book,
  BookFilter,
  BookListItem,
  Category,
  PagedResult,
} from "@/types";

export const booksApi = {
  async list(filter: BookFilter = {}): Promise<PagedResult<BookListItem>> {
    const { data } = await apiClient.get<PagedResult<BookListItem>>("/books", {
      params: filter,
    });
    return data;
  },

  async getById(id: string): Promise<Book> {
    const { data } = await apiClient.get<Book>(`/books/${id}`);
    return data;
  },

  async getBySlug(slug: string): Promise<Book> {
    const { data } = await apiClient.get<Book>(`/books/slug/${slug}`);
    return data;
  },

  async featured(count = 10): Promise<BookListItem[]> {
    const { data } = await apiClient.get<BookListItem[]>(`/books/featured?count=${count}`);
    return data;
  },

  async search(query: string): Promise<BookListItem[]> {
    const { data } = await apiClient.get<BookListItem[]>(
      `/books/search?q=${encodeURIComponent(query)}`,
    );
    return data;
  },
};

export const categoriesApi = {
  async list(): Promise<Category[]> {
    const { data } = await apiClient.get<Category[]>("/categories");
    return data;
  },
};

export const regionsApi = {
  async list() {
    const { data } = await apiClient.get("/regions");
    return data;
  },
};

export const nashriyotlarApi = {
  async list() {
    const { data } = await apiClient.get("/nashriyotlar");
    return data;
  },
};

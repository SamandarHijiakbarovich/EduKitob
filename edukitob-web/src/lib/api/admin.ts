import { apiClient, API_BASE_URL, tokenStorage } from "./client";

export const adminApi = {
  // Dashboard
  async stats() {
    const { data } = await apiClient.get("/dashboard/stats");
    return data;
  },
  async revenueChart() {
    const { data } = await apiClient.get("/dashboard/revenue-chart");
    return data;
  },
  async topBooks(count = 10) {
    const { data } = await apiClient.get(`/dashboard/top-books?count=${count}`);
    return data;
  },
  async ordersByRegion() {
    const { data } = await apiClient.get("/dashboard/orders-by-region");
    return data;
  },

  // Orders
  async allOrders(params: any = {}) {
    const { data } = await apiClient.get("/orders", { params });
    return data;
  },
  async updateOrderStatus(id: string, status: number, comment?: string) {
    const { data } = await apiClient.put(`/orders/${id}/status`, { status, comment });
    return data;
  },
  async dispatchToCourier(orderId: string) {
    const { data } = await apiClient.post(`/courier/dispatch/${orderId}`);
    return data;
  },

  // Users
  async allUsers(params: any = {}) {
    const { data } = await apiClient.get("/users", { params });
    return data;
  },
  async toggleUserActive(id: string) {
    const { data } = await apiClient.put(`/users/${id}/toggle-active`);
    return data;
  },

  // Books
  async createBook(payload: any) {
    const { data } = await apiClient.post("/books", payload);
    return data;
  },
  async updateBook(id: string, payload: any) {
    const { data } = await apiClient.put(`/books/${id}`, payload);
    return data;
  },
  async deleteBook(id: string) {
    return apiClient.delete(`/books/${id}`);
  },

  // Nashriyotlar
  async createNashriyot(payload: any) {
    const { data } = await apiClient.post("/nashriyotlar", payload);
    return data;
  },

  // Upload
  async uploadBookCover(file: File): Promise<{ url: string }> {
    const form = new FormData();
    form.append("file", file);
    const token = tokenStorage.get();
    const res = await fetch(`${API_BASE_URL}/api/files/upload/book-cover`, {
      method: "POST",
      body: form,
      headers: { Authorization: `Bearer ${token}` },
    });
    if (!res.ok) throw new Error("Upload failed");
    return res.json();
  },

  // Audit
  async auditLogs(params: any = {}) {
    const { data } = await apiClient.get("/audit", { params });
    return data;
  },
  async auditDetail(id: string) {
    const { data } = await apiClient.get(`/audit/${id}`);
    return data;
  },
  async auditStats() {
    const { data } = await apiClient.get("/audit/stats");
    return data;
  },
  async auditEntityTypes(): Promise<string[]> {
    const { data } = await apiClient.get("/audit/entity-types");
    return data;
  },
  async auditActions(): Promise<string[]> {
    const { data } = await apiClient.get("/audit/actions");
    return data;
  },

  // Reports
  async downloadOrdersExcel() {
    const token = tokenStorage.get();
    const res = await fetch(`${API_BASE_URL}/api/reports/orders/excel`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    return res.blob();
  },
  async downloadBooksStockExcel() {
    const token = tokenStorage.get();
    const res = await fetch(`${API_BASE_URL}/api/reports/books/stock-excel`, {
      headers: { Authorization: `Bearer ${token}` },
    });
    return res.blob();
  },
};

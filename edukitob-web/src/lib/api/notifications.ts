import { apiClient } from "./client";

export interface NotificationItem {
  id: string;
  title: string;
  message: string;
  type?: string | null;
  isRead: boolean;
  actionUrl?: string | null;
  createdAt: string;
}

export const notificationsApi = {
  async getMy(unreadOnly = false, page = 1, pageSize = 20) {
    const { data } = await apiClient.get<{
      items: NotificationItem[];
      totalCount: number;
      unreadCount: number;
      page: number;
      pageSize: number;
    }>(`/notifications`, { params: { unreadOnly, page, pageSize } });
    return data;
  },

  async markAsRead(id: string) {
    return apiClient.put(`/notifications/${id}/read`);
  },

  async markAllAsRead() {
    return apiClient.put(`/notifications/read-all`);
  },

  async unreadCount() {
    const { data } = await apiClient.get<{ count: number }>(`/notifications/unread-count`);
    return data.count;
  },
};

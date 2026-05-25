import { API_BASE_URL } from "./api/client";

/**
 * Backend'dan kelgan rasmlar URL'ini to'liq URL ga aylantiradi.
 * - /uploads/books/x.jpg → http://localhost:5191/uploads/books/x.jpg
 * - http://... → o'zgartirmaydi
 */
export function imageUrl(path: string | null | undefined): string {
  if (!path) return "";
  if (path.startsWith("http://") || path.startsWith("https://")) return path;
  if (path.startsWith("/")) return API_BASE_URL + path;
  return API_BASE_URL + "/" + path;
}

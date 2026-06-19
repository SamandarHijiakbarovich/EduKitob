export type UserRole = "Admin" | "Repetitor" | "Diller" | "Nashriyot" | "Mijoz";

export interface User {
  id: string;
  fullName: string;
  phone: string;
  email?: string | null;
  role: UserRole;
  isActive: boolean;
  isVerified: boolean;
  telegramId?: string | null;
  regionName?: string | null;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: User;
}

export interface Region {
  id: string;
  name: string;
  nameUz: string;
  code: string;
}

export interface Category {
  id: string;
  name: string;
  slug: string;
  iconUrl?: string | null;
  sortOrder: number;
  children?: Category[];
}

export interface Book {
  id: string;
  title: string;
  author?: string | null;
  description?: string | null;
  coverImageUrl?: string | null;
  isbn?: string | null;
  publishedYear?: number | null;
  pageCount?: number | null;
  price: number;
  discountPrice?: number | null;
  effectivePrice: number;
  stockQuantity: number;
  isAvailable: boolean;
  isFeatured: boolean;
  slug: string;
  rating: number;
  reviewCount: number;
  viewCount: number;
  nashriyotName: string;
  nashriyotId: string;
  categoryName: string;
  categoryId: string;
  imageUrls?: string[];
  createdAt: string;
}

export interface BookListItem {
  id: string;
  title: string;
  author?: string | null;
  coverImageUrl?: string | null;
  price: number;
  discountPrice?: number | null;
  effectivePrice: number;
  isAvailable: boolean;
  stockQuantity: number;
  slug: string;
  rating: number;
  reviewCount: number;
  nashriyotName: string;
  categoryName: string;
  isFeatured: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface CartItem {
  id: string;
  bookId: string;
  bookTitle: string;
  bookCover?: string | null;
  nashriyotName?: string;
  unitPrice: number;
  quantity: number;
  totalPrice: number;
  isAvailable: boolean;
}

export interface Cart {
  items: CartItem[];
  totalAmount: number;
  itemCount: number;
}

export type OrderStatus =
  | "Yangi"
  | "Tasdiqlangan"
  | "Yig_ilmoqda"
  | "YetkazilmOqda"
  | "Yetkazildi"
  | "Bekor_qilindi"
  | "Qaytarildi";

export type PaymentMethod = "Naqd" | "Karta" | "Click" | "Payme";

export type PaymentStatus =
  | "Kutilmoqda"
  | "TasdiqKutilmoqda"
  | "Tolangan"
  | "BekorQilindi";

export interface OrderItem {
  bookId: string;
  bookTitle: string;
  bookCoverUrl?: string | null;
  nashriyotName: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface Order {
  id: string;
  orderNumber: string;
  status: OrderStatus;
  statusLabel: string;
  subTotal: number;
  deliveryFee: number;
  discountAmount: number;
  totalAmount: number;
  deliveryAddress: string;
  note?: string | null;
  trackingNumber?: string | null;
  isTelegramOrder: boolean;
  paymentMethod?: PaymentMethod | null;
  paymentStatus: PaymentStatus;
  paymentStatusLabel: string;
  paymentReceiptUrl?: string | null;
  paidAt?: string | null;
  userFullName: string;
  userPhone: string;
  dillerName?: string | null;
  items: OrderItem[];
  createdAt: string;
  deliveredAt?: string | null;
}

export interface OrderListItem {
  id: string;
  orderNumber: string;
  status: OrderStatus;
  statusLabel: string;
  totalAmount: number;
  itemCount: number;
  userFullName: string;
  userPhone: string;
  isTelegramOrder: boolean;
  paymentMethod?: PaymentMethod | null;
  paymentStatus: PaymentStatus;
  paymentStatusLabel: string;
  paymentReceiptUrl?: string | null;
  trackingNumber?: string | null;
  createdAt: string;
}

export interface BookFilter {
  search?: string;
  categoryId?: string;
  nashriyotId?: string;
  minPrice?: number;
  maxPrice?: number;
  isAvailable?: boolean;
  isFeatured?: boolean;
  sortBy?: string;
  sortDesc?: boolean;
  page?: number;
  pageSize?: number;
}

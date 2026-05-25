"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useAuthStore } from "@/store/auth";
import { BookOpen, ShoppingCart, User, LogOut, Search, Menu, X, Shield, Heart, Bell } from "lucide-react";
import { useT } from "@/store/i18n";
import { LanguageSwitcher } from "./LanguageSwitcher";
import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { cartApi, notificationsApi } from "@/lib/api";

export function Header() {
  const { user, isAuthenticated, logout } = useAuthStore();
  const [menuOpen, setMenuOpen] = useState(false);
  const pathname = usePathname();
  const t = useT();

  const isAdminPage = pathname?.startsWith("/admin");

  const { data: cart } = useQuery({
    queryKey: ["cart"],
    queryFn: () => cartApi.get(),
    enabled: isAuthenticated && !isAdminPage,
  });

  const { data: unreadCount = 0 } = useQuery({
    queryKey: ["notifications", "unread-count"],
    queryFn: () => notificationsApi.unreadCount(),
    enabled: isAuthenticated && !isAdminPage,
    refetchInterval: 30_000, // har 30 soniya
  });

  if (isAdminPage) return null;

  return (
    <header className="sticky top-0 z-50 bg-cream/95 backdrop-blur border-b border-[var(--border)]">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="flex items-center justify-between h-20 sm:h-24">
          {/* Logo */}
          <Link href="/" className="flex items-center group" aria-label="EduKitob">
            {/* eslint-disable-next-line @next/next/no-img-element */}
            <img src="/logo.svg" alt="EduKitob" className="h-14 sm:h-16 w-auto" />
          </Link>

          {/* Desktop nav */}
          <nav className="hidden md:flex items-center gap-8">
            <Link
              href="/catalog"
              className="text-sm font-medium text-warm-gray hover:text-navy transition-colors"
            >
              {t("nav.books")}
            </Link>
            <Link
              href="/catalog?featured=true"
              className="text-sm font-medium text-warm-gray hover:text-navy transition-colors"
            >
              {t("nav.featured")}
            </Link>
            <Link
              href="/#about"
              className="text-sm font-medium text-warm-gray hover:text-navy transition-colors"
            >
              {t("nav.about")}
            </Link>
          </nav>

          {/* Right side */}
          <div className="flex items-center gap-3">
            <LanguageSwitcher />

            <Link
              href="/catalog"
              className="p-2 rounded-lg hover:bg-cream-deep transition-colors"
              aria-label={t("common.search")}
            >
              <Search className="w-5 h-5 text-warm-gray" />
            </Link>

            {isAuthenticated && (
              <>
                <Link
                  href="/notifications"
                  className="relative p-2 rounded-lg hover:bg-cream-deep transition-colors"
                  aria-label="Bildirishnomalar"
                >
                  <Bell className="w-5 h-5 text-warm-gray" />
                  {unreadCount > 0 && (
                    <span className="absolute -top-1 -right-1 min-w-5 h-5 px-1 bg-red-500 text-white text-[10px] font-bold rounded-full flex items-center justify-center">
                      {unreadCount > 99 ? "99+" : unreadCount}
                    </span>
                  )}
                </Link>
                <Link
                  href="/wishlist"
                  className="relative p-2 rounded-lg hover:bg-cream-deep transition-colors"
                  aria-label="Sevimlilar"
                >
                  <Heart className="w-5 h-5 text-warm-gray" />
                </Link>
                <Link
                  href="/cart"
                  className="relative p-2 rounded-lg hover:bg-cream-deep transition-colors"
                >
                  <ShoppingCart className="w-5 h-5 text-warm-gray" />
                  {cart && cart.itemCount > 0 && (
                    <span className="absolute -top-1 -right-1 w-5 h-5 bg-orange text-white text-[10px] font-bold rounded-full flex items-center justify-center">
                      {cart.itemCount}
                    </span>
                  )}
                </Link>
              </>
            )}

            {isAuthenticated ? (
              <div className="hidden md:flex items-center gap-2">
                {user?.role === "Admin" && (
                  <Link
                    href="/admin"
                    className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg bg-navy text-cream text-xs font-semibold hover:bg-navy-soft transition-colors"
                  >
                    <Shield className="w-3.5 h-3.5" />
                    {t("nav.adminPanel")}
                  </Link>
                )}
                <Link
                  href="/profile"
                  className="flex items-center gap-2 px-3 py-2 rounded-lg hover:bg-cream-deep transition-colors"
                >
                  <User className="w-4 h-4 text-warm-gray" />
                  <span className="text-sm font-medium text-navy">
                    {user?.fullName?.split(" ")[0]}
                  </span>
                </Link>
                <button
                  onClick={logout}
                  className="p-2 rounded-lg hover:bg-cream-deep transition-colors"
                  aria-label={t("nav.logout")}
                >
                  <LogOut className="w-4 h-4 text-warm-gray" />
                </button>
              </div>
            ) : (
              <div className="hidden md:flex items-center gap-2">
                <Link
                  href="/login"
                  className="text-sm font-medium text-warm-gray hover:text-navy transition-colors px-3 py-2"
                >
                  {t("nav.login")}
                </Link>
                <Link
                  href="/register"
                  className="text-sm font-semibold bg-orange hover:bg-orange-dark text-white px-4 py-2 rounded-xl transition-colors"
                >
                  {t("nav.register")}
                </Link>
              </div>
            )}

            <button
              className="md:hidden p-2"
              onClick={() => setMenuOpen(!menuOpen)}
            >
              {menuOpen ? <X className="w-6 h-6" /> : <Menu className="w-6 h-6" />}
            </button>
          </div>
        </div>

        {/* Mobile menu */}
        {menuOpen && (
          <div className="md:hidden py-4 border-t border-[var(--border)] space-y-2">
            <Link href="/catalog" className="block py-2 text-sm font-medium">
              Kitoblar
            </Link>
            <Link href="/catalog?featured=true" className="block py-2 text-sm font-medium">
              Tanlangan
            </Link>
            {isAuthenticated ? (
              <>
                <Link href="/profile" className="block py-2 text-sm font-medium">
                  Profilim
                </Link>
                <Link href="/orders" className="block py-2 text-sm font-medium">
                  Buyurtmalarim
                </Link>
                <button onClick={logout} className="block py-2 text-sm font-medium text-red-600">
                  Chiqish
                </button>
              </>
            ) : (
              <>
                <Link href="/login" className="block py-2 text-sm font-medium">
                  Kirish
                </Link>
                <Link href="/register" className="block py-2 text-sm font-semibold text-orange">
                  Ro&apos;yxatdan o&apos;tish
                </Link>
              </>
            )}
          </div>
        )}
      </div>
    </header>
  );
}

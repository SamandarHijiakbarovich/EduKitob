"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useAuthStore } from "@/store/auth";
import {
  LayoutDashboard,
  BookOpen,
  Package,
  Users,
  Building2,
  LogOut,
  Settings,
  Activity,
  Menu,
  X,
} from "lucide-react";

const navItems = [
  { href: "/admin/dashboard", label: "Dashboard", icon: LayoutDashboard },
  { href: "/admin/books", label: "Kitoblar", icon: BookOpen },
  { href: "/admin/orders", label: "Buyurtmalar", icon: Package },
  { href: "/admin/users", label: "Foydalanuvchilar", icon: Users },
  { href: "/admin/nashriyotlar", label: "Nashriyotlar", icon: Building2 },
  { href: "/admin/activity", label: "Activity Log", icon: Activity },
];

export default function AdminLayout({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const pathname = usePathname();
  const { user, isAuthenticated, isLoading, logout } = useAuthStore();
  const [mobileOpen, setMobileOpen] = useState(false);

  useEffect(() => {
    if (isLoading) return;
    if (!isAuthenticated) {
      router.push("/login?from=" + pathname);
      return;
    }
    if (user?.role !== "Admin") {
      router.push("/");
    }
  }, [isAuthenticated, isLoading, user, router, pathname]);

  // Sahifa o'zgarganda menyu yopiladi
  useEffect(() => setMobileOpen(false), [pathname]);

  if (isLoading || !user || user.role !== "Admin") {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }

  return (
    <div className="flex min-h-[calc(100vh-64px)]">
      {/* Mobile top bar */}
      <div className="lg:hidden fixed top-0 left-0 right-0 z-40 h-14 bg-navy text-cream flex items-center justify-between px-4 border-b border-white/10">
        <div className="font-display font-bold">Admin</div>
        <button
          onClick={() => setMobileOpen(!mobileOpen)}
          className="p-2 -mr-2 rounded-lg hover:bg-white/10"
        >
          {mobileOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
        </button>
      </div>

      {/* Mobile backdrop */}
      {mobileOpen && (
        <div
          className="lg:hidden fixed inset-0 bg-black/50 z-40"
          onClick={() => setMobileOpen(false)}
        />
      )}

      {/* Sidebar (desktop static + mobile drawer) */}
      <aside
        className={`
          fixed lg:sticky inset-y-0 left-0 z-50
          w-64 bg-navy text-cream flex flex-col
          transform transition-transform lg:transform-none
          ${mobileOpen ? "translate-x-0" : "-translate-x-full lg:translate-x-0"}
          top-0 lg:top-auto h-screen lg:h-auto
        `}
      >
        <div className="p-6 border-b border-white/10">
          <div className="text-xs uppercase tracking-wider text-warm-light mb-1">
            Admin Panel
          </div>
          <div className="font-display font-bold text-lg truncate">{user.fullName}</div>
        </div>

        <nav className="flex-1 p-4 space-y-1 overflow-y-auto">
          {navItems.map((item) => {
            const Icon = item.icon;
            const active = pathname.startsWith(item.href);
            return (
              <Link
                key={item.href}
                href={item.href}
                className={`flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm font-medium transition-colors ${
                  active
                    ? "bg-orange text-white"
                    : "text-warm-light hover:bg-white/5 hover:text-cream"
                }`}
              >
                <Icon className="w-4 h-4" />
                {item.label}
              </Link>
            );
          })}
        </nav>

        <div className="p-4 border-t border-white/10 space-y-1">
          <Link
            href="/"
            className="flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm text-warm-light hover:bg-white/5 hover:text-cream"
          >
            <Settings className="w-4 h-4" />
            Saytga qaytish
          </Link>
          <button
            onClick={async () => { await logout(); router.push("/"); }}
            className="w-full flex items-center gap-3 px-3 py-2.5 rounded-xl text-sm text-red-300 hover:bg-red-500/10"
          >
            <LogOut className="w-4 h-4" />
            Chiqish
          </button>
        </div>
      </aside>

      <main className="flex-1 bg-cream-soft overflow-x-auto pt-14 lg:pt-0">
        {children}
      </main>
    </div>
  );
}

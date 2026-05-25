"use client";

import { useQuery } from "@tanstack/react-query";
import { adminApi } from "@/lib/api";
import { formatMoney } from "@/lib/utils";
import {
  Users,
  BookOpen,
  Package,
  TrendingUp,
  Download,
} from "lucide-react";
import { toast } from "sonner";

export default function AdminDashboardPage() {
  const { data: stats } = useQuery({
    queryKey: ["admin", "stats"],
    queryFn: () => adminApi.stats(),
  });

  const { data: top } = useQuery({
    queryKey: ["admin", "top-books"],
    queryFn: () => adminApi.topBooks(5),
  });

  const { data: byRegion } = useQuery({
    queryKey: ["admin", "by-region"],
    queryFn: () => adminApi.ordersByRegion(),
  });

  async function download(type: "orders" | "books") {
    try {
      const blob =
        type === "orders"
          ? await adminApi.downloadOrdersExcel()
          : await adminApi.downloadBooksStockExcel();
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = type === "orders" ? "buyurtmalar.xlsx" : "kitoblar_zaxirasi.xlsx";
      a.click();
      URL.revokeObjectURL(url);
      toast.success("Yuklab olindi!");
    } catch {
      toast.error("Xato");
    }
  }

  return (
    <div className="p-8">
      <div className="flex items-center justify-between mb-8">
        <h1 className="font-display font-bold text-3xl text-navy">Dashboard</h1>
        <div className="flex gap-2">
          <button
            onClick={() => download("orders")}
            className="inline-flex items-center gap-2 bg-white px-4 py-2 rounded-xl text-sm font-medium border border-[var(--border)] hover:bg-cream-deep"
          >
            <Download className="w-4 h-4" /> Buyurtmalar Excel
          </button>
          <button
            onClick={() => download("books")}
            className="inline-flex items-center gap-2 bg-white px-4 py-2 rounded-xl text-sm font-medium border border-[var(--border)] hover:bg-cream-deep"
          >
            <Download className="w-4 h-4" /> Zaxira Excel
          </button>
        </div>
      </div>

      {/* Stat cards */}
      {stats && (
        <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-8">
          <StatCard
            icon={Users}
            label="Foydalanuvchilar"
            value={stats.users.total}
            sub={`Repetitor: ${stats.users.repetitorlar}`}
            color="bg-blue-50 text-blue-600"
          />
          <StatCard
            icon={BookOpen}
            label="Kitoblar"
            value={stats.books.total}
            sub={`Mavjud: ${stats.books.available}`}
            color="bg-purple-50 text-purple-600"
          />
          <StatCard
            icon={Package}
            label="Buyurtmalar"
            value={stats.orders.total}
            sub={`Yangi: ${stats.orders.pending}`}
            color="bg-orange-50 text-orange-600"
          />
          <StatCard
            icon={TrendingUp}
            label="Bu oy daromad"
            value={formatMoney(stats.revenue.thisMonth)}
            sub={`Bugun: ${formatMoney(stats.revenue.today)}`}
            color="bg-green-50 text-green-600"
            big
          />
        </div>
      )}

      <div className="grid lg:grid-cols-2 gap-6">
        {/* Top books */}
        <div className="bg-white rounded-2xl p-6 border border-[var(--border)]">
          <h3 className="font-display font-bold text-xl mb-4">🏆 TOP Kitoblar</h3>
          {!top || top.length === 0 ? (
            <p className="text-warm-gray text-sm">Hali sotuv yo&apos;q</p>
          ) : (
            <div className="space-y-3">
              {top.map((b: any, i: number) => (
                <div key={b.bookId} className="flex items-center gap-3 pb-3 border-b last:border-0">
                  <div className="w-8 h-8 rounded-full bg-orange/10 text-orange flex items-center justify-center font-bold text-sm">
                    {i + 1}
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="font-medium text-sm truncate">{b.title}</p>
                    <p className="text-xs text-warm-gray">{b.nashriyot}</p>
                  </div>
                  <div className="text-right">
                    <p className="font-bold text-sm">{b.soldCount} dona</p>
                    <p className="text-xs text-orange">{formatMoney(b.revenue)}</p>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>

        {/* By region */}
        <div className="bg-white rounded-2xl p-6 border border-[var(--border)]">
          <h3 className="font-display font-bold text-xl mb-4">📍 Viloyat bo&apos;yicha</h3>
          {!byRegion || byRegion.length === 0 ? (
            <p className="text-warm-gray text-sm">Ma&apos;lumot yo&apos;q</p>
          ) : (
            <div className="space-y-2">
              {byRegion.map((r: any) => (
                <div key={r.region} className="flex items-center justify-between text-sm">
                  <span>{r.region}</span>
                  <div className="flex items-center gap-3">
                    <span className="text-warm-gray">{r.orderCount} ta</span>
                    <span className="font-bold">{formatMoney(r.revenue)}</span>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

function StatCard({
  icon: Icon,
  label,
  value,
  sub,
  color,
  big,
}: {
  icon: any;
  label: string;
  value: string | number;
  sub?: string;
  color: string;
  big?: boolean;
}) {
  return (
    <div className="bg-white rounded-2xl p-6 border border-[var(--border)]">
      <div className={`w-10 h-10 rounded-xl ${color} flex items-center justify-center mb-3`}>
        <Icon className="w-5 h-5" />
      </div>
      <p className="text-xs text-warm-gray uppercase tracking-wider mb-1">{label}</p>
      <p className={`font-display font-bold ${big ? "text-xl" : "text-3xl"} text-navy`}>{value}</p>
      {sub && <p className="text-xs text-warm-gray mt-1">{sub}</p>}
    </div>
  );
}

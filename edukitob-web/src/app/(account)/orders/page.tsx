"use client";

import { useEffect } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { ordersApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatMoney, formatDateTime } from "@/lib/utils";
import { Package, ChevronRight } from "lucide-react";

const STATUS_COLORS: Record<string, string> = {
  Yangi: "bg-blue-100 text-blue-700",
  Tasdiqlangan: "bg-purple-100 text-purple-700",
  Yig_ilmoqda: "bg-yellow-100 text-yellow-700",
  YetkazilmOqda: "bg-orange-100 text-orange-700",
  Yetkazildi: "bg-green-100 text-green-700",
  Bekor_qilindi: "bg-red-100 text-red-700",
  Qaytarildi: "bg-gray-100 text-gray-700",
};

export default function OrdersPage() {
  const router = useRouter();
  const { isAuthenticated, isLoading } = useAuthStore();

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/orders");
  }, [isAuthenticated, isLoading, router]);

  const { data, isLoading: ordersLoading } = useQuery({
    queryKey: ["orders", "my"],
    queryFn: () => ordersApi.my(1, 50),
    enabled: isAuthenticated,
  });

  if (ordersLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <h1 className="font-display font-bold text-4xl text-navy mb-8">
        Buyurtmalarim
      </h1>

      {!data || data.items.length === 0 ? (
        <div className="text-center py-20 card">
          <Package className="w-20 h-20 text-warm-light mx-auto mb-6" />
          <h2 className="font-display font-bold text-2xl mb-3">
            Hali buyurtma yo&apos;q
          </h2>
          <p className="text-warm-gray mb-6">
            Kitoblarni ko&apos;rib chiqing va buyurtma bering
          </p>
          <Link
            href="/catalog"
            className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3 rounded-2xl font-semibold transition-colors"
          >
            Kitoblarni ko&apos;rish
          </Link>
        </div>
      ) : (
        <div className="space-y-3">
          {data.items.map((order) => (
            <Link
              key={order.id}
              href={`/orders/${order.id}`}
              className="block bg-white rounded-2xl p-5 border border-[var(--border)] hover:shadow-md transition-shadow"
            >
              <div className="flex items-center justify-between">
                <div className="flex-1 min-w-0">
                  <div className="flex items-center gap-3 mb-2">
                    <span className="font-mono font-semibold text-navy">
                      {order.orderNumber}
                    </span>
                    <span
                      className={`px-2 py-1 rounded-full text-xs font-semibold ${
                        STATUS_COLORS[order.status] ?? "bg-gray-100 text-gray-700"
                      }`}
                    >
                      {order.statusLabel}
                    </span>
                  </div>
                  <p className="text-sm text-warm-gray">
                    {formatDateTime(order.createdAt)} · {order.itemCount} ta mahsulot
                  </p>
                </div>
                <div className="flex items-center gap-4">
                  <div className="font-display font-bold text-xl text-orange">
                    {formatMoney(order.totalAmount)}
                  </div>
                  <ChevronRight className="w-5 h-5 text-warm-light" />
                </div>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}

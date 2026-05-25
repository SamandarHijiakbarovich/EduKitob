"use client";

import { useEffect } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { notificationsApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatDateTime } from "@/lib/utils";
import { Bell, BellOff, Check } from "lucide-react";
import { toast } from "sonner";

export default function NotificationsPage() {
  const router = useRouter();
  const qc = useQueryClient();
  const { isAuthenticated, isLoading } = useAuthStore();

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/notifications");
  }, [isAuthenticated, isLoading, router]);

  const { data, isLoading: loading } = useQuery({
    queryKey: ["notifications"],
    queryFn: () => notificationsApi.getMy(false, 1, 50),
    enabled: isAuthenticated,
    refetchInterval: 60_000, // har 1 minut
  });

  const markRead = useMutation({
    mutationFn: (id: string) => notificationsApi.markAsRead(id),
    onSuccess: () => qc.invalidateQueries({ queryKey: ["notifications"] }),
  });

  const markAll = useMutation({
    mutationFn: () => notificationsApi.markAllAsRead(),
    onSuccess: () => {
      toast.success("Hammasi o'qildi");
      qc.invalidateQueries({ queryKey: ["notifications"] });
    },
  });

  if (loading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <div className="flex items-center justify-between mb-8">
        <div className="flex items-center gap-3">
          <Bell className="w-8 h-8 text-orange" />
          <h1 className="font-display font-bold text-3xl sm:text-4xl text-navy">
            Bildirishnomalar
            {data && data.unreadCount > 0 && (
              <span className="ml-2 text-sm bg-orange text-white px-2.5 py-1 rounded-full font-semibold">
                {data.unreadCount} yangi
              </span>
            )}
          </h1>
        </div>
        {data && data.unreadCount > 0 && (
          <button
            onClick={() => markAll.mutate()}
            disabled={markAll.isPending}
            className="text-sm text-orange hover:underline disabled:opacity-50"
          >
            ✓ Hammasini o&apos;qish
          </button>
        )}
      </div>

      {!data || data.items.length === 0 ? (
        <div className="text-center py-20 card">
          <BellOff className="w-20 h-20 text-warm-light mx-auto mb-6" />
          <h2 className="font-display font-bold text-2xl mb-3">
            Hali bildirishnomalar yo&apos;q
          </h2>
          <p className="text-warm-gray">
            Buyurtmangiz holati o&apos;zgarganda bu yerda ko&apos;rinadi
          </p>
        </div>
      ) : (
        <div className="space-y-2">
          {data.items.map((n) => (
            <div
              key={n.id}
              className={`card flex items-start gap-4 transition-all ${
                n.isRead ? "opacity-70" : "border-orange/30 bg-orange/5"
              }`}
            >
              {/* Dot indicator */}
              <div className="pt-2">
                <div
                  className={`w-2.5 h-2.5 rounded-full ${
                    n.isRead ? "bg-warm-light" : "bg-orange animate-pulse"
                  }`}
                />
              </div>

              {/* Content */}
              <div className="flex-1 min-w-0">
                <div className="flex items-start justify-between gap-3 mb-1 flex-wrap">
                  <h3 className="font-semibold text-navy">{n.title}</h3>
                  <span className="text-xs text-warm-light whitespace-nowrap">
                    {formatDateTime(n.createdAt)}
                  </span>
                </div>
                <p className="text-sm text-warm-gray mb-2">{n.message}</p>
                <div className="flex items-center gap-3 text-xs">
                  {n.actionUrl && (
                    <Link
                      href={n.actionUrl}
                      className="text-orange hover:underline font-medium"
                    >
                      Ko&apos;rish →
                    </Link>
                  )}
                  {!n.isRead && (
                    <button
                      onClick={() => markRead.mutate(n.id)}
                      className="inline-flex items-center gap-1 text-warm-gray hover:text-navy"
                    >
                      <Check className="w-3 h-3" /> O&apos;qildi
                    </button>
                  )}
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      <p className="text-xs text-warm-light text-center mt-6">
        🔄 Avtomatik yangilanish: har 1 minut
      </p>
    </div>
  );
}

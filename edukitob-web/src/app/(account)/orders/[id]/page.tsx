"use client";

import { use } from "react";
import Link from "next/link";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { ordersApi } from "@/lib/api";
import { formatMoney, formatDateTime } from "@/lib/utils";
import { BookOpen, ArrowLeft, XCircle } from "lucide-react";
import { toast } from "sonner";

export default function OrderDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const queryClient = useQueryClient();

  const { data: order, isLoading } = useQuery({
    queryKey: ["order", id],
    queryFn: () => ordersApi.getById(id),
  });

  const cancelOrder = useMutation({
    mutationFn: (reason: string) => ordersApi.cancel(id, reason),
    onSuccess: () => {
      toast.success("Buyurtma bekor qilindi");
      queryClient.invalidateQueries({ queryKey: ["order", id] });
      queryClient.invalidateQueries({ queryKey: ["orders"] });
    },
    onError: (e: any) => toast.error(e?.response?.data?.error || "Xato"),
  });

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!order) {
    return <div className="text-center py-20 text-red-500">Topilmadi</div>;
  }

  const canCancel = order.status === "Yangi" || order.status === "Tasdiqlangan";

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <Link
        href="/orders"
        className="inline-flex items-center gap-2 text-sm text-warm-gray hover:text-orange mb-6"
      >
        <ArrowLeft className="w-4 h-4" />
        Buyurtmalarga qaytish
      </Link>

      <div className="card mb-6">
        <div className="flex items-start justify-between mb-4">
          <div>
            <h1 className="font-display font-bold text-3xl text-navy mb-1">
              {order.orderNumber}
            </h1>
            <p className="text-sm text-warm-gray">
              {formatDateTime(order.createdAt)}
            </p>
          </div>
          <span className="bg-orange/10 text-orange px-3 py-1.5 rounded-full text-sm font-semibold">
            {order.statusLabel}
          </span>
        </div>

        <div className="grid sm:grid-cols-2 gap-4 mt-6 pt-6 border-t border-[var(--border)]">
          <div>
            <p className="text-xs text-warm-light uppercase tracking-wider mb-1">
              Manzil
            </p>
            <p className="text-sm">{order.deliveryAddress}</p>
          </div>
          <div>
            <p className="text-xs text-warm-light uppercase tracking-wider mb-1">
              Telefon
            </p>
            <p className="text-sm">{order.userPhone}</p>
          </div>
          {order.note && (
            <div className="sm:col-span-2">
              <p className="text-xs text-warm-light uppercase tracking-wider mb-1">Izoh</p>
              <p className="text-sm">{order.note}</p>
            </div>
          )}
        </div>
      </div>

      <div className="card mb-6">
        <h3 className="font-display font-bold text-xl mb-4">Mahsulotlar</h3>
        <div className="space-y-3">
          {order.items.map((item, idx) => (
            <div key={idx} className="flex gap-4 pb-3 border-b border-[var(--border)] last:border-0 last:pb-0">
              <div className="w-14 h-20 rounded-lg bg-gradient-to-br from-orange/80 to-orange-dark flex items-center justify-center flex-shrink-0">
                <BookOpen className="w-6 h-6 text-white/80" />
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-xs text-warm-light mb-1">{item.nashriyotName}</p>
                <p className="font-display font-bold">{item.bookTitle}</p>
                <p className="text-sm text-warm-gray">
                  {item.quantity} × {formatMoney(item.unitPrice)}
                </p>
              </div>
              <div className="font-bold text-navy whitespace-nowrap">
                {formatMoney(item.totalPrice)}
              </div>
            </div>
          ))}
        </div>

        <div className="border-t border-[var(--border)] mt-4 pt-4 space-y-2 text-sm">
          <div className="flex justify-between text-warm-gray">
            <span>Mahsulot</span>
            <span>{formatMoney(order.subTotal)}</span>
          </div>
          <div className="flex justify-between text-warm-gray">
            <span>Yetkazish</span>
            <span>{formatMoney(order.deliveryFee)}</span>
          </div>
          <div className="border-t border-[var(--border)] pt-2 flex justify-between font-bold text-lg">
            <span>Jami</span>
            <span className="text-orange">{formatMoney(order.totalAmount)}</span>
          </div>
        </div>
      </div>

      <div className="flex flex-wrap gap-3 mb-3">
        {order.status === "Yangi" && (
          <Link
            href={`/orders/${id}/payment`}
            className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold"
          >
            💳 To&apos;lov qilish
          </Link>
        )}

        {order.status !== "Yangi" && order.status !== "Bekor_qilindi" && (
          <Link
            href={`/orders/${id}/tracking`}
            className="inline-flex items-center gap-2 bg-navy hover:bg-navy-deep text-cream px-6 py-3.5 rounded-2xl font-semibold"
          >
            📦 Tracking ko&apos;rish
          </Link>
        )}
      </div>

      {canCancel && (
        <button
          onClick={() => {
            const reason = prompt("Bekor qilish sababi?");
            if (reason) cancelOrder.mutate(reason);
          }}
          className="inline-flex items-center gap-2 text-red-500 hover:underline text-sm font-medium"
        >
          <XCircle className="w-4 h-4" />
          Buyurtmani bekor qilish
        </button>
      )}
    </div>
  );
}

"use client";

import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { adminApi, paymentsApi } from "@/lib/api";
import { imageUrl } from "@/lib/imageUrl";
import { formatMoney, formatDateTime } from "@/lib/utils";
import { toast } from "sonner";
import { Truck, ExternalLink, Check, Receipt } from "lucide-react";
import Link from "next/link";

const PAYMENT_BADGES: Record<string, { label: string; color: string }> = {
  Kutilmoqda: { label: "To'lov kutilmoqda", color: "bg-gray-100 text-gray-600" },
  TasdiqKutilmoqda: { label: "Tasdiq kutilmoqda", color: "bg-amber-100 text-amber-700" },
  Tolangan: { label: "To'langan", color: "bg-green-100 text-green-700" },
  BekorQilindi: { label: "Bekor qilindi", color: "bg-red-100 text-red-700" },
};

const STATUSES = [
  { value: 1, label: "Yangi", color: "bg-blue-100 text-blue-700" },
  { value: 2, label: "Tasdiqlangan", color: "bg-purple-100 text-purple-700" },
  { value: 3, label: "Yig'ilmoqda", color: "bg-yellow-100 text-yellow-700" },
  { value: 4, label: "Yetkazilmoqda", color: "bg-orange-100 text-orange-700" },
  { value: 5, label: "Yetkazildi", color: "bg-green-100 text-green-700" },
  { value: 6, label: "Bekor qilindi", color: "bg-red-100 text-red-700" },
];

export default function AdminOrdersPage() {
  const qc = useQueryClient();
  const [statusFilter, setStatusFilter] = useState<number | undefined>();
  const [page, setPage] = useState(1);

  const { data, isLoading } = useQuery({
    queryKey: ["admin", "orders", { statusFilter, page }],
    queryFn: () => adminApi.allOrders({ status: statusFilter, page, pageSize: 20 }),
  });

  const updateStatus = useMutation({
    mutationFn: ({ id, status }: { id: string; status: number }) =>
      adminApi.updateOrderStatus(id, status),
    onSuccess: () => {
      toast.success("Holat yangilandi");
      qc.invalidateQueries({ queryKey: ["admin", "orders"] });
    },
    onError: () => toast.error("Xato"),
  });

  const confirmPayment = useMutation({
    mutationFn: (id: string) => paymentsApi.confirm(id),
    onSuccess: () => {
      toast.success("💳 To'lov tasdiqlandi");
      qc.invalidateQueries({ queryKey: ["admin", "orders"] });
    },
    onError: (e: any) => toast.error(e?.response?.data?.error || "Tasdiqlab bo'lmadi"),
  });

  const dispatch = useMutation({
    mutationFn: (id: string) => adminApi.dispatchToCourier(id),
    onSuccess: (data) => {
      toast.success(`📦 Kuryerga yuborildi: ${data.trackingNumber}`);
      qc.invalidateQueries({ queryKey: ["admin", "orders"] });
    },
    onError: (e: any) => toast.error(e?.response?.data?.error || "Yuborib bo'lmadi"),
  });

  return (
    <div className="p-8">
      <h1 className="font-display font-bold text-3xl text-navy mb-6">Buyurtmalar</h1>

      <div className="flex gap-2 mb-4 flex-wrap">
        <button
          onClick={() => { setStatusFilter(undefined); setPage(1); }}
          className={`px-4 py-2 rounded-xl text-sm font-medium ${!statusFilter ? "bg-navy text-cream" : "bg-white text-navy"}`}
        >
          Hammasi
        </button>
        {STATUSES.map((s) => (
          <button
            key={s.value}
            onClick={() => { setStatusFilter(s.value); setPage(1); }}
            className={`px-4 py-2 rounded-xl text-sm font-medium ${statusFilter === s.value ? "bg-navy text-cream" : `${s.color}`}`}
          >
            {s.label}
          </button>
        ))}
      </div>

      <div className="bg-white rounded-2xl border border-[var(--border)] overflow-hidden">
        {isLoading ? (
          <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-20 text-warm-gray">Buyurtmalar yo&apos;q</div>
        ) : (
          <table className="w-full text-sm">
            <thead className="bg-cream-deep text-left text-xs uppercase tracking-wider text-warm-gray">
              <tr>
                <th className="px-4 py-3">Raqam</th>
                <th className="px-4 py-3">Mijoz</th>
                <th className="px-4 py-3">Telefon</th>
                <th className="px-4 py-3">Sana</th>
                <th className="px-4 py-3">Sum</th>
                <th className="px-4 py-3">To&apos;lov</th>
                <th className="px-4 py-3">Holat</th>
                <th className="px-4 py-3 text-right">Amal</th>
              </tr>
            </thead>
            <tbody>
              {data.items.map((o: any) => (
                <tr key={o.id} className="border-t border-[var(--border)]">
                  <td className="px-4 py-3 font-mono font-medium">{o.orderNumber}</td>
                  <td className="px-4 py-3">{o.userFullName}</td>
                  <td className="px-4 py-3 text-warm-gray">{o.userPhone}</td>
                  <td className="px-4 py-3 text-warm-gray">{formatDateTime(o.createdAt)}</td>
                  <td className="px-4 py-3 font-bold">{formatMoney(o.totalAmount)}</td>
                  <td className="px-4 py-3">
                    <div className="flex flex-col gap-1.5 items-start">
                      <span
                        className={`px-2 py-0.5 rounded-md text-[11px] font-medium ${
                          PAYMENT_BADGES[o.paymentStatus]?.color || "bg-gray-100 text-gray-600"
                        }`}
                      >
                        {PAYMENT_BADGES[o.paymentStatus]?.label || o.paymentStatusLabel}
                      </span>
                      <div className="flex items-center gap-2">
                        {o.paymentReceiptUrl && (
                          <a
                            href={imageUrl(o.paymentReceiptUrl)}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="inline-flex items-center gap-1 text-[11px] text-navy hover:text-orange underline"
                          >
                            <Receipt className="w-3 h-3" /> Chek
                          </a>
                        )}
                        {o.paymentStatus === "TasdiqKutilmoqda" && (
                          <button
                            onClick={() => confirmPayment.mutate(o.id)}
                            disabled={confirmPayment.isPending}
                            className="inline-flex items-center gap-1 bg-green-600/10 hover:bg-green-600/20 text-green-700 px-2 py-0.5 rounded-md text-[11px] font-medium disabled:opacity-50"
                          >
                            <Check className="w-3 h-3" /> Tasdiqlash
                          </button>
                        )}
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3">
                    <select
                      value={STATUSES.find((s) => s.label === o.statusLabel)?.value || 1}
                      onChange={(e) => updateStatus.mutate({ id: o.id, status: Number(e.target.value) })}
                      className="px-2 py-1 rounded-lg text-xs bg-cream-soft outline-none"
                    >
                      {STATUSES.map((s) => (
                        <option key={s.value} value={s.value}>{s.label}</option>
                      ))}
                    </select>
                  </td>
                  <td className="px-4 py-3 text-right">
                    <div className="inline-flex items-center gap-2">
                      {o.trackingNumber ? (
                        <Link
                          href={`/orders/${o.id}/tracking`}
                          target="_blank"
                          className="inline-flex items-center gap-1 text-xs text-green-700 hover:underline"
                          title={`Tracking: ${o.trackingNumber}`}
                        >
                          <ExternalLink className="w-3 h-3" />
                          {o.trackingNumber}
                        </Link>
                      ) : (
                        <button
                          onClick={() => {
                            if (confirm(`'${o.orderNumber}' kuryerga yuborilsinmi?`))
                              dispatch.mutate(o.id);
                          }}
                          disabled={dispatch.isPending}
                          className="inline-flex items-center gap-1 bg-orange/10 hover:bg-orange/20 text-orange px-2.5 py-1 rounded-lg text-xs font-medium disabled:opacity-50"
                          title="Kuryerga yuborish"
                        >
                          <Truck className="w-3 h-3" />
                          Yuborish
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}

        {data && data.totalPages > 1 && (
          <div className="flex items-center justify-between p-4 border-t">
            <p className="text-sm text-warm-gray">
              Jami: <span className="font-semibold">{data.totalCount}</span>
            </p>
            <div className="flex gap-2">
              <button disabled={!data.hasPreviousPage} onClick={() => setPage(page - 1)} className="px-3 py-1.5 rounded-lg border disabled:opacity-40">←</button>
              <span className="text-sm self-center">{data.page}/{data.totalPages}</span>
              <button disabled={!data.hasNextPage} onClick={() => setPage(page + 1)} className="px-3 py-1.5 rounded-lg border disabled:opacity-40">→</button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

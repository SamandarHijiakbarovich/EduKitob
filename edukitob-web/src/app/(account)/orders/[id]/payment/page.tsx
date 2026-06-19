"use client";

import { use, useRef, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ordersApi, paymentsApi, type PaymentProvider } from "@/lib/api";
import { formatMoney } from "@/lib/utils";
import {
  ArrowLeft,
  Loader2,
  CreditCard,
  Banknote,
  Check,
  Copy,
  Upload,
  Landmark,
} from "lucide-react";
import { toast } from "sonner";

const METHODS: {
  id: PaymentProvider;
  name: string;
  desc: string;
  bgClass: string;
}[] = [
  {
    id: "card",
    name: "Karta orqali",
    desc: "Kartaga o'tkazma qilib, chekni yuklang",
    bgClass: "from-navy to-[#1a2744]",
  },
  {
    id: "click",
    name: "Click",
    desc: "Click.uz orqali bank kartasi yoki telefon hisobi",
    bgClass: "from-[#00BFFF] to-[#0094D1]",
  },
  {
    id: "payme",
    name: "Payme",
    desc: "Payme.uz orqali tezkor to'lov",
    bgClass: "from-[#27CCBE] to-[#1FAA9E]",
  },
  {
    id: "cash",
    name: "Naqd to'lov",
    desc: "Yetkazib berishda kuryerga naqd",
    bgClass: "from-orange to-orange-dark",
  },
];

export default function PaymentPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const [selected, setSelected] = useState<PaymentProvider>("card");
  const [processing, setProcessing] = useState(false);
  const [receiptUrl, setReceiptUrl] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const fileInputRef = useRef<HTMLInputElement>(null);

  const { data: order, isLoading } = useQuery({
    queryKey: ["order", id],
    queryFn: () => ordersApi.getById(id),
  });

  const { data: methods } = useQuery({
    queryKey: ["payment-methods"],
    queryFn: () => paymentsApi.getMethods(),
  });

  async function handleUpload(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    setUploading(true);
    try {
      const { url } = await paymentsApi.uploadReceipt(file);
      setReceiptUrl(url);
      toast.success("Chek yuklandi");
    } catch (err: any) {
      toast.error(err?.message || "Chek yuklab bo'lmadi");
    } finally {
      setUploading(false);
    }
  }

  function copyCard() {
    const num = methods?.card.cardNumber?.replace(/\s/g, "");
    if (num) {
      navigator.clipboard.writeText(num);
      toast.success("Karta raqami nusxalandi");
    }
  }

  async function handlePay() {
    if (!order) return;
    setProcessing(true);
    try {
      if (selected === "cash") {
        await paymentsApi.chooseCash(id);
        toast.success("Buyurtma qabul qilindi! Kuryer aloqaga chiqadi.");
        setTimeout(() => (window.location.href = `/orders/${id}`), 1200);
        return;
      }

      if (selected === "card") {
        if (!receiptUrl) {
          toast.error("Avval to'lov chekini yuklang");
          setProcessing(false);
          return;
        }
        await paymentsApi.submitReceipt(id, receiptUrl);
        toast.success("Chek yuborildi! To'lov admin tomonidan tasdiqlanadi.");
        setTimeout(() => (window.location.href = `/orders/${id}`), 1400);
        return;
      }

      // Click / Payme
      const { url } = await paymentsApi.createLink(id, selected);
      toast.info(`${selected === "click" ? "Click" : "Payme"} sahifasiga yo'naltirilmoqda...`);
      setTimeout(() => (window.location.href = url), 600);
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "To'lovni amalga oshirib bo'lmadi");
      setProcessing(false);
    }
  }

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!order) {
    return <div className="text-center py-20 text-red-500">Buyurtma topilmadi</div>;
  }

  const payButtonLabel =
    selected === "cash"
      ? "Buyurtmani tasdiqlash"
      : selected === "card"
        ? "To'lovni yuborish"
        : `To'lash — ${formatMoney(order.totalAmount)}`;

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <Link
        href={`/orders/${id}`}
        className="inline-flex items-center gap-2 text-sm text-warm-gray hover:text-orange mb-6"
      >
        <ArrowLeft className="w-4 h-4" /> Buyurtmaga qaytish
      </Link>

      <div className="text-center mb-8">
        <h1 className="font-display font-bold text-4xl text-navy mb-2">
          To&apos;lov turini tanlang
        </h1>
        <p className="text-warm-gray">
          Buyurtma: <span className="font-mono font-semibold text-navy">{order.orderNumber}</span>
        </p>
      </div>

      <div className="grid lg:grid-cols-5 gap-6">
        {/* Payment methods */}
        <div className="lg:col-span-3 space-y-3">
          {METHODS.map((m) => {
            const isSelected = selected === m.id;
            return (
              <div key={m.id}>
                <button
                  onClick={() => setSelected(m.id)}
                  className={`w-full text-left bg-white rounded-2xl p-5 border-2 transition-all ${
                    isSelected
                      ? "border-orange shadow-md"
                      : "border-[var(--border-subtle)] hover:border-[var(--border-default)]"
                  }`}
                >
                  <div className="flex items-center gap-4">
                    <div
                      className={`w-14 h-14 rounded-xl bg-gradient-to-br ${m.bgClass} flex items-center justify-center text-white shrink-0`}
                    >
                      {m.id === "cash" ? (
                        <Banknote className="w-7 h-7" />
                      ) : m.id === "card" ? (
                        <Landmark className="w-7 h-7" />
                      ) : (
                        <span className="font-bold text-xs uppercase">{m.name}</span>
                      )}
                    </div>

                    <div className="flex-1">
                      <div className="font-display font-bold text-lg text-navy">{m.name}</div>
                      <div className="text-sm text-warm-gray mt-0.5">{m.desc}</div>
                    </div>

                    <div
                      className={`w-6 h-6 rounded-full border-2 flex items-center justify-center transition-all ${
                        isSelected ? "bg-orange border-orange" : "border-[var(--border-default)]"
                      }`}
                    >
                      {isSelected && <Check className="w-4 h-4 text-white" strokeWidth={3} />}
                    </div>
                  </div>
                </button>

                {/* Card transfer panel */}
                {isSelected && m.id === "card" && (
                  <div className="mt-3 bg-white rounded-2xl p-5 border-2 border-orange/30 space-y-4">
                    <div className="bg-gradient-to-br from-navy to-[#1a2744] rounded-2xl p-5 text-cream">
                      <div className="text-xs uppercase tracking-wider text-cream/60 mb-1">
                        {methods?.card.bank || "Karta"}
                      </div>
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-xl tracking-wider">
                          {methods?.card.cardNumber || "•••• •••• •••• ••••"}
                        </span>
                        <button
                          onClick={copyCard}
                          className="p-2 rounded-lg bg-cream/10 hover:bg-cream/20 transition-colors"
                          title="Nusxalash"
                        >
                          <Copy className="w-4 h-4" />
                        </button>
                      </div>
                      <div className="mt-3 text-sm text-cream/80">
                        {methods?.card.cardHolder}
                      </div>
                    </div>

                    <p className="text-sm text-warm-gray">
                      Yuqoridagi kartaga{" "}
                      <span className="font-semibold text-navy">{formatMoney(order.totalAmount)}</span>{" "}
                      o&apos;tkazing va to&apos;lov chekini (skrinshot) yuklang.
                    </p>

                    <input
                      ref={fileInputRef}
                      type="file"
                      accept="image/*"
                      onChange={handleUpload}
                      className="hidden"
                    />

                    {receiptUrl ? (
                      <div className="flex items-center gap-3 bg-green-50 border border-green-200 rounded-xl p-3">
                        <Check className="w-5 h-5 text-green-600 shrink-0" />
                        <span className="text-sm text-green-700 flex-1">Chek yuklandi</span>
                        <button
                          onClick={() => fileInputRef.current?.click()}
                          className="text-xs text-warm-gray hover:text-navy underline"
                        >
                          O&apos;zgartirish
                        </button>
                      </div>
                    ) : (
                      <button
                        onClick={() => fileInputRef.current?.click()}
                        disabled={uploading}
                        className="w-full inline-flex items-center justify-center gap-2 border-2 border-dashed border-[var(--border-default)] hover:border-orange rounded-xl py-4 text-sm text-warm-gray hover:text-orange transition-colors disabled:opacity-50"
                      >
                        {uploading ? (
                          <Loader2 className="w-4 h-4 animate-spin" />
                        ) : (
                          <Upload className="w-4 h-4" />
                        )}
                        {uploading ? "Yuklanmoqda..." : "To'lov chekini yuklash"}
                      </button>
                    )}
                  </div>
                )}
              </div>
            );
          })}

          {/* Note */}
          <div className="bg-cream-deep border border-[var(--border-subtle)] rounded-2xl p-4 text-sm text-warm-gray mt-4">
            🔒 Karta ma&apos;lumotlaringiz EduKitob serverida saqlanmaydi. To&apos;lov
            tasdiqlangach buyurtmangiz qayta ishlovga olinadi.
          </div>
        </div>

        {/* Order summary */}
        <aside className="lg:col-span-2 lg:sticky lg:top-20 h-fit">
          <div className="bg-white rounded-2xl p-6 border border-[var(--border-subtle)]">
            <h3 className="font-display font-bold text-xl mb-4">Buyurtma jami</h3>

            <div className="space-y-2 mb-4">
              {order.items.map((item, idx) => (
                <div key={idx} className="text-sm flex justify-between text-warm-gray">
                  <span className="line-clamp-1 mr-2">
                    {item.bookTitle} × {item.quantity}
                  </span>
                  <span className="whitespace-nowrap">{formatMoney(item.totalPrice)}</span>
                </div>
              ))}
            </div>

            <div className="border-t border-[var(--border-subtle)] pt-4 space-y-2 text-sm">
              <div className="flex justify-between text-warm-gray">
                <span>Mahsulot</span>
                <span>{formatMoney(order.subTotal)}</span>
              </div>
              <div className="flex justify-between text-warm-gray">
                <span>Yetkazish</span>
                <span>{formatMoney(order.deliveryFee)}</span>
              </div>
              <div className="border-t border-[var(--border-subtle)] pt-2 flex justify-between font-bold text-xl">
                <span>Jami:</span>
                <span className="text-orange">{formatMoney(order.totalAmount)}</span>
              </div>
            </div>

            <button
              onClick={handlePay}
              disabled={processing}
              className="w-full mt-6 inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold transition-colors disabled:opacity-50"
            >
              {processing ? (
                <Loader2 className="w-4 h-4 animate-spin" />
              ) : selected === "cash" ? (
                <Banknote className="w-4 h-4" />
              ) : (
                <CreditCard className="w-4 h-4" />
              )}
              {payButtonLabel}
            </button>

            <p className="text-xs text-warm-light text-center mt-3">
              {selected === "cash"
                ? "Kuryer aloqaga chiqib, naqd to'lovni qabul qiladi"
                : selected === "card"
                  ? "Chek admin tomonidan tekshiriladi"
                  : "Xavfsiz to'lov tizimiga yo'naltirilasiz"}
            </p>
          </div>
        </aside>
      </div>
    </div>
  );
}

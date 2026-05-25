"use client";

import { use, useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ordersApi, paymentsApi, type PaymentProvider } from "@/lib/api";
import { formatMoney } from "@/lib/utils";
import { ArrowLeft, Loader2, CreditCard, Banknote, Check } from "lucide-react";
import { toast } from "sonner";

const METHODS: {
  id: PaymentProvider;
  name: string;
  logo: string;
  desc: string;
  bgClass: string;
}[] = [
  {
    id: "click",
    name: "Click",
    logo: "/payment/click.svg",
    desc: "Click.uz orqali bank kartasi yoki telefon hisobi",
    bgClass: "from-[#00BFFF] to-[#0094D1]",
  },
  {
    id: "payme",
    name: "Payme",
    logo: "/payment/payme.svg",
    desc: "Payme.uz orqali tezkor to'lov",
    bgClass: "from-[#27CCBE] to-[#1FAA9E]",
  },
  {
    id: "cash",
    name: "Naqd to'lov",
    logo: "",
    desc: "Yetkazib berishda kuryerga naqd",
    bgClass: "from-orange to-orange-dark",
  },
];

export default function PaymentPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const [selected, setSelected] = useState<PaymentProvider>("click");
  const [processing, setProcessing] = useState(false);

  const { data: order, isLoading } = useQuery({
    queryKey: ["order", id],
    queryFn: () => ordersApi.getById(id),
  });

  async function handlePay() {
    if (!order) return;
    setProcessing(true);
    try {
      if (selected === "cash") {
        toast.success("Buyurtma qabul qilindi! Kuryer aloqaga chiqadi.");
        // 2 soniyadan keyin orderlarga qaytamiz
        setTimeout(() => {
          window.location.href = `/orders/${id}`;
        }, 1500);
        return;
      }

      const { url } = await paymentsApi.createLink(id, selected);
      toast.info(`${selected === "click" ? "Click" : "Payme"} sahifasiga yo'naltirilmoqda...`);
      // To'lov tizimi sahifasiga o'tamiz
      setTimeout(() => {
        window.location.href = url;
      }, 600);
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "To'lov yaratib bo'lmadi");
      setProcessing(false);
    }
  }

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!order) {
    return <div className="text-center py-20 text-red-500">Buyurtma topilmadi</div>;
  }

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
              <button
                key={m.id}
                onClick={() => setSelected(m.id)}
                className={`w-full text-left bg-white rounded-2xl p-5 border-2 transition-all ${
                  isSelected
                    ? "border-orange shadow-md"
                    : "border-[var(--border-subtle)] hover:border-[var(--border-default)]"
                }`}
              >
                <div className="flex items-center gap-4">
                  {/* Logo / icon */}
                  <div
                    className={`w-14 h-14 rounded-xl bg-gradient-to-br ${m.bgClass} flex items-center justify-center text-white shrink-0`}
                  >
                    {m.id === "cash" ? (
                      <Banknote className="w-7 h-7" />
                    ) : (
                      <span className="font-bold text-xs uppercase">{m.name}</span>
                    )}
                  </div>

                  <div className="flex-1">
                    <div className="font-display font-bold text-lg text-navy">
                      {m.name}
                    </div>
                    <div className="text-sm text-warm-gray mt-0.5">{m.desc}</div>
                  </div>

                  {/* Radio */}
                  <div
                    className={`w-6 h-6 rounded-full border-2 flex items-center justify-center transition-all ${
                      isSelected
                        ? "bg-orange border-orange"
                        : "border-[var(--border-default)]"
                    }`}
                  >
                    {isSelected && <Check className="w-4 h-4 text-white" strokeWidth={3} />}
                  </div>
                </div>
              </button>
            );
          })}

          {/* Note */}
          <div className="bg-cream-deep border border-[var(--border-subtle)] rounded-2xl p-4 text-sm text-warm-gray mt-4">
            🔒 To&apos;lov xavfsiz Click yoki Payme tizimida amalga oshiriladi.
            EduKitob sizning karta ma&apos;lumotlaringizni saqlamaydi.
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
                <>
                  <Banknote className="w-4 h-4" /> Buyurtmani tasdiqlash
                </>
              ) : (
                <>
                  <CreditCard className="w-4 h-4" /> To&apos;lash — {formatMoney(order.totalAmount)}
                </>
              )}
            </button>

            <p className="text-xs text-warm-light text-center mt-3">
              {selected === "cash"
                ? "Kuryer aloqaga chiqib, naqd to'lovni qabul qiladi"
                : "Xavfsiz to'lov tizimiga yo'naltirilasiz"}
            </p>
          </div>
        </aside>
      </div>
    </div>
  );
}

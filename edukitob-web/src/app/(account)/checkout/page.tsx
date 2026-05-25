"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { cartApi, ordersApi, deliveryApi, regionsApi, promoApi } from "@/lib/api";
import type { DeliveryQuote } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatMoney } from "@/lib/utils";
import { Loader2, BookOpen, Truck, MapPin, Tag, X, Check } from "lucide-react";
import { toast } from "sonner";

export default function CheckoutPage() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { isAuthenticated, isLoading } = useAuthStore();

  const [address, setAddress] = useState("");
  const [note, setNote] = useState("");
  const [regionId, setRegionId] = useState("");
  const [selectedProvider, setSelectedProvider] = useState<string>("");
  const [promoCode, setPromoCode] = useState("");
  const [appliedPromo, setAppliedPromo] = useState<any>(null);
  const [promoChecking, setPromoChecking] = useState(false);

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/checkout");
  }, [isAuthenticated, isLoading, router]);

  const { data: cart } = useQuery({
    queryKey: ["cart"],
    queryFn: () => cartApi.get(),
    enabled: isAuthenticated,
  });

  const { data: regions } = useQuery({
    queryKey: ["regions"],
    queryFn: () => regionsApi.list(),
  });

  // Toshkent shahri (default sender)
  const senderRegionId = regions?.find((r: any) => r.code === "TSH")?.id || regions?.[0]?.id;

  // Yetkazish narxlari
  const { data: deliveryQuotes } = useQuery({
    queryKey: ["delivery", "quotes", senderRegionId, regionId],
    queryFn: () => deliveryApi.getQuotes(senderRegionId!, regionId, 1),
    enabled: !!senderRegionId && !!regionId,
  });

  // Tanlangan variant
  const selectedQuote = deliveryQuotes?.find((q) => q.provider === selectedProvider) ?? deliveryQuotes?.[0];
  const deliveryPrice = selectedQuote?.price ?? 15000;
  const subTotal = cart?.totalAmount ?? 0;
  const discount = appliedPromo?.discount ?? 0;
  const finalTotal = Math.max(0, subTotal + deliveryPrice - discount);

  async function applyPromo() {
    if (!promoCode.trim() || !cart) return;
    setPromoChecking(true);
    try {
      const result = await promoApi.validate(promoCode.trim().toUpperCase(), subTotal, deliveryPrice);
      setAppliedPromo(result);
      toast.success(result.message);
    } catch (e: any) {
      setAppliedPromo(null);
      toast.error(e?.response?.data?.error || "Promo-kod yaroqsiz");
    } finally {
      setPromoChecking(false);
    }
  }

  function removePromo() {
    setAppliedPromo(null);
    setPromoCode("");
  }

  const submit = useMutation({
    mutationFn: async () => {
      if (!cart) throw new Error("No cart");
      return ordersApi.create({
        items: cart.items.map((i) => ({ bookId: i.bookId, quantity: i.quantity })),
        deliveryAddress: address,
        note: note || undefined,
      });
    },
    onSuccess: async (order) => {
      toast.success(`Buyurtma yaratildi: ${order.orderNumber}`);
      await cartApi.clear();
      queryClient.invalidateQueries({ queryKey: ["cart"] });
      // To'lov sahifasiga yo'naltiramiz
      router.push(`/orders/${order.id}/payment`);
    },
    onError: (e: any) =>
      toast.error(e?.response?.data?.error || "Xato yuz berdi"),
  });

  if (!cart || cart.items.length === 0) {
    return (
      <div className="text-center py-20">
        <p className="text-warm-gray">Savat bo&apos;sh</p>
      </div>
    );
  }

  return (
    <div className="max-w-5xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <h1 className="font-display font-bold text-4xl text-navy mb-8">
        Buyurtmani rasmiylashtirish
      </h1>

      <div className="grid lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-6">
          <div className="card">
            <h3 className="font-display font-bold text-xl mb-4 flex items-center gap-2">
              <MapPin className="w-5 h-5 text-orange" />
              Yetkazish manzili
            </h3>

            <label className="text-sm font-medium mb-1.5 block">Viloyat *</label>
            <select
              value={regionId}
              onChange={(e) => setRegionId(e.target.value)}
              required
              className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30 mb-4"
            >
              <option value="">Tanlang...</option>
              {regions?.map((r: any) => (
                <option key={r.id} value={r.id}>{r.name}</option>
              ))}
            </select>

            <label className="text-sm font-medium mb-1.5 block">To&apos;liq manzil *</label>
            <textarea
              value={address}
              onChange={(e) => setAddress(e.target.value)}
              placeholder="Masalan: Yunusobod tumani, Shifokorlar ko'chasi 12-uy, 5-xonadon"
              required
              minLength={10}
              rows={3}
              className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
            />
          </div>

          {/* Yetkazish turi */}
          {regionId && deliveryQuotes && deliveryQuotes.length > 0 && (
            <div className="card">
              <h3 className="font-display font-bold text-xl mb-4 flex items-center gap-2">
                <Truck className="w-5 h-5 text-orange" />
                Yetkazish turi
              </h3>
              <div className="space-y-2">
                {deliveryQuotes.map((q) => {
                  const isSelected = (selectedProvider || deliveryQuotes[0]?.provider) === q.provider;
                  const icon =
                    q.provider === "BTS" ? "🚀" :
                    q.provider === "EMU" ? "📮" :
                    q.provider === "UzPost" ? "📬" : "🚚";
                  return (
                    <button
                      key={q.provider}
                      type="button"
                      onClick={() => setSelectedProvider(q.provider)}
                      className={`w-full text-left flex items-center gap-3 p-4 rounded-xl border-2 transition-all ${
                        isSelected ? "border-orange bg-orange/5" : "border-[var(--border-subtle)] hover:bg-cream-deep"
                      }`}
                    >
                      <span className="text-2xl">{icon}</span>
                      <div className="flex-1 min-w-0">
                        <div className="font-semibold text-navy">{q.displayName}</div>
                        <div className="text-xs text-warm-gray">
                          {q.description ?? `${q.estimatedDays} kun ichida`}
                        </div>
                      </div>
                      <div className="text-right">
                        <div className="font-bold text-orange">{formatMoney(q.price)}</div>
                        <div className="text-xs text-warm-light">{q.estimatedDays} kun</div>
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>
          )}

          {/* Promo code */}
          <div className="card">
            <h3 className="font-display font-bold text-xl mb-4 flex items-center gap-2">
              <Tag className="w-5 h-5 text-orange" />
              Promo-kod
            </h3>
            {appliedPromo ? (
              <div className="flex items-center justify-between p-4 bg-green-50 border border-green-200 rounded-xl">
                <div className="flex items-center gap-2">
                  <Check className="w-5 h-5 text-green-600" />
                  <div>
                    <div className="font-semibold text-green-700">{appliedPromo.code}</div>
                    <div className="text-xs text-green-600">{appliedPromo.message}</div>
                  </div>
                </div>
                <button
                  type="button"
                  onClick={removePromo}
                  className="p-1 hover:bg-green-100 rounded-lg"
                >
                  <X className="w-4 h-4 text-green-700" />
                </button>
              </div>
            ) : (
              <div className="flex gap-2">
                <input
                  value={promoCode}
                  onChange={(e) => setPromoCode(e.target.value.toUpperCase())}
                  placeholder="WELCOME10"
                  className="flex-1 px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30 uppercase"
                />
                <button
                  type="button"
                  onClick={applyPromo}
                  disabled={!promoCode || promoChecking}
                  className="px-5 bg-navy text-cream rounded-xl text-sm font-semibold hover:bg-navy-deep disabled:opacity-50"
                >
                  {promoChecking ? <Loader2 className="w-4 h-4 animate-spin" /> : "Tekshirish"}
                </button>
              </div>
            )}
          </div>

          <div className="card">
            <h3 className="font-display font-bold text-xl mb-4">Izoh (ixtiyoriy)</h3>
            <textarea
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder="Qo'shimcha ma'lumotlar..."
              rows={2}
              className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
            />
          </div>

          <div className="card">
            <h3 className="font-display font-bold text-xl mb-4">To&apos;lov</h3>
            <div className="grid grid-cols-3 gap-2">
              <div className="flex flex-col items-center gap-1 p-3 bg-cream-soft rounded-xl">
                <span className="font-bold text-sky-600 text-sm">Click</span>
                <span className="text-xs text-warm-light">Karta</span>
              </div>
              <div className="flex flex-col items-center gap-1 p-3 bg-cream-soft rounded-xl">
                <span className="font-bold text-teal-600 text-sm">Payme</span>
                <span className="text-xs text-warm-light">Karta</span>
              </div>
              <div className="flex flex-col items-center gap-1 p-3 bg-cream-soft rounded-xl">
                <span className="text-lg">💵</span>
                <span className="text-xs text-warm-light">Naqd</span>
              </div>
            </div>
            <p className="text-xs text-warm-light mt-3">
              ✓ To&apos;lov turini keyingi qadamda tanlaysiz
            </p>
          </div>
        </div>

        {/* Summary */}
        <aside className="lg:sticky lg:top-20 h-fit">
          <div className="card">
            <h3 className="font-display font-bold text-xl mb-4">Buyurtma</h3>

            <div className="space-y-3 mb-4">
              {cart.items.map((item) => (
                <div key={item.id} className="flex gap-3">
                  <div className="w-12 h-16 rounded-lg bg-gradient-to-br from-orange/80 to-orange-dark flex items-center justify-center flex-shrink-0">
                    <BookOpen className="w-5 h-5 text-white/80" />
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-sm font-medium line-clamp-2">{item.bookTitle}</p>
                    <p className="text-xs text-warm-gray">
                      {item.quantity} × {formatMoney(item.unitPrice)}
                    </p>
                  </div>
                </div>
              ))}
            </div>

            <div className="border-t border-[var(--border)] pt-4 space-y-2 text-sm mb-4">
              <div className="flex justify-between text-warm-gray">
                <span>Mahsulot</span>
                <span>{formatMoney(cart.totalAmount)}</span>
              </div>
              <div className="flex justify-between text-warm-gray">
                <span>Yetkazish {selectedQuote && `(${selectedQuote.displayName})`}</span>
                <span>{formatMoney(deliveryPrice)}</span>
              </div>
              {appliedPromo && discount > 0 && (
                <div className="flex justify-between text-green-600 font-medium">
                  <span>🎁 Chegirma ({appliedPromo.code})</span>
                  <span>−{formatMoney(discount)}</span>
                </div>
              )}
              <div className="border-t border-[var(--border-subtle)] pt-2 flex justify-between font-bold text-base">
                <span>Jami</span>
                <span className="text-orange">{formatMoney(finalTotal)}</span>
              </div>
            </div>

            <button
              onClick={() => submit.mutate()}
              disabled={submit.isPending || address.length < 10 || !regionId}
              className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold transition-colors disabled:opacity-50"
            >
              {submit.isPending && <Loader2 className="w-4 h-4 animate-spin" />}
              To&apos;lovga o&apos;tish →
            </button>
          </div>
        </aside>
      </div>
    </div>
  );
}

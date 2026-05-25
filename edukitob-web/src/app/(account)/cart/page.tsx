"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { cartApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatMoney } from "@/lib/utils";
import { imageUrl } from "@/lib/imageUrl";
import { ShoppingCart, Trash2, BookOpen, ArrowRight } from "lucide-react";
import { toast } from "sonner";

export default function CartPage() {
  const router = useRouter();
  const { isAuthenticated, isLoading } = useAuthStore();
  const queryClient = useQueryClient();

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/cart");
  }, [isAuthenticated, isLoading, router]);

  const { data: cart, isLoading: cartLoading } = useQuery({
    queryKey: ["cart"],
    queryFn: () => cartApi.get(),
    enabled: isAuthenticated,
  });

  const removeItem = useMutation({
    mutationFn: (id: string) => cartApi.removeItem(id),
    onSuccess: () => {
      toast.success("O'chirildi");
      queryClient.invalidateQueries({ queryKey: ["cart"] });
    },
  });

  const clearCart = useMutation({
    mutationFn: () => cartApi.clear(),
    onSuccess: () => {
      toast.success("Savat tozalandi");
      queryClient.invalidateQueries({ queryKey: ["cart"] });
    },
  });

  if (isLoading || cartLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }

  if (!cart || cart.items.length === 0) {
    return (
      <div className="max-w-3xl mx-auto px-4 py-20 text-center">
        <ShoppingCart className="w-20 h-20 text-warm-light mx-auto mb-6" />
        <h1 className="font-display font-bold text-3xl text-navy mb-3">
          Savat bo&apos;sh
        </h1>
        <p className="text-warm-gray mb-6">
          Kitoblarni ko&apos;rib chiqing va yoqqanlarini savatga qo&apos;shing
        </p>
        <Link
          href="/catalog"
          className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3 rounded-2xl font-semibold transition-colors"
        >
          <BookOpen className="w-4 h-4" />
          Kitoblarni ko&apos;rish
        </Link>
      </div>
    );
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <div className="flex items-center justify-between mb-8">
        <h1 className="font-display font-bold text-4xl text-navy">Savat</h1>
        <button
          onClick={() => clearCart.mutate()}
          className="text-sm text-red-500 hover:underline"
        >
          Tozalash
        </button>
      </div>

      <div className="grid lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-3">
          {cart.items.map((item) => (
            <div
              key={item.id}
              className="bg-white rounded-2xl p-4 border border-[var(--border)] flex gap-4"
            >
              <div className="w-20 h-28 sm:w-24 sm:h-32 rounded-xl bg-gradient-to-br from-orange/80 to-orange-dark flex items-center justify-center text-white flex-shrink-0">
                {item.bookCover ? (
                  // eslint-disable-next-line @next/next/no-img-element
                  <img src={imageUrl(item.bookCover)} alt="" className="w-full h-full object-cover rounded-xl" />
                ) : (
                  <BookOpen className="w-8 h-8" />
                )}
              </div>
              <div className="flex-1 min-w-0">
                <p className="text-xs text-warm-light mb-1">{item.nashriyotName}</p>
                <h3 className="font-display font-bold text-base mb-1 line-clamp-2">
                  {item.bookTitle}
                </h3>
                <p className="text-sm text-warm-gray mb-2">
                  {item.quantity} × {formatMoney(item.unitPrice)}
                </p>
                <p className="font-bold text-orange text-lg">
                  {formatMoney(item.totalPrice)}
                </p>
              </div>
              <button
                onClick={() => removeItem.mutate(item.id)}
                className="text-warm-light hover:text-red-500 self-start"
                title="O'chirish"
              >
                <Trash2 className="w-5 h-5" />
              </button>
            </div>
          ))}
        </div>

        {/* Summary */}
        <aside className="lg:sticky lg:top-20 h-fit">
          <div className="bg-white rounded-2xl p-6 border border-[var(--border)]">
            <h3 className="font-display font-bold text-xl mb-4">Buyurtma jami</h3>
            <div className="space-y-2 text-sm mb-4">
              <div className="flex justify-between text-warm-gray">
                <span>Mahsulot ({cart.itemCount} ta)</span>
                <span>{formatMoney(cart.totalAmount)}</span>
              </div>
              <div className="flex justify-between text-warm-gray">
                <span>Yetkazish</span>
                <span>15,000 so&apos;m</span>
              </div>
              <div className="border-t border-[var(--border)] pt-2 flex justify-between font-bold text-navy text-base">
                <span>Jami</span>
                <span>{formatMoney(cart.totalAmount + 15000)}</span>
              </div>
            </div>
            <Link
              href="/checkout"
              className="w-full inline-flex items-center justify-center gap-2 bg-navy hover:bg-navy-soft text-cream px-6 py-3.5 rounded-2xl font-semibold transition-colors"
            >
              Buyurtma berish
              <ArrowRight className="w-4 h-4" />
            </Link>
          </div>
        </aside>
      </div>
    </div>
  );
}

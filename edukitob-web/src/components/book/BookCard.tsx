"use client";

import Link from "next/link";
import { Star, BookOpen, Heart } from "lucide-react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { BookListItem } from "@/types";
import { formatMoney } from "@/lib/utils";
import { imageUrl } from "@/lib/imageUrl";
import { wishlistApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { toast } from "sonner";

export function BookCard({ book }: { book: BookListItem }) {
  const hasDiscount = book.discountPrice && book.discountPrice < book.price;
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const qc = useQueryClient();

  const { data: favCheck } = useQuery({
    queryKey: ["wishlist", "check", book.id],
    queryFn: () => wishlistApi.check(book.id),
    enabled: isAuthenticated,
  });

  const toggleFav = useMutation({
    mutationFn: () => wishlistApi.toggle(book.id),
    onSuccess: (data) => {
      toast.success(data.message);
      qc.invalidateQueries({ queryKey: ["wishlist"] });
    },
  });

  function handleFavClick(e: React.MouseEvent) {
    e.preventDefault();
    e.stopPropagation();
    if (!isAuthenticated) {
      toast.info("Avval tizimga kiring");
      return;
    }
    toggleFav.mutate();
  }

  return (
    <Link
      href={`/books/${book.slug}`}
      className="group block bg-white rounded-2xl overflow-hidden border border-[var(--border-subtle)] hover:shadow-lg transition-all duration-200 hover:-translate-y-1"
    >
      {/* Cover */}
      <div className="aspect-[3/4] bg-gradient-to-br from-orange/80 to-orange-dark flex items-center justify-center relative overflow-hidden">
        {book.coverImageUrl ? (
          // eslint-disable-next-line @next/next/no-img-element
          <img
            src={imageUrl(book.coverImageUrl)}
            alt={book.title}
            className="w-full h-full object-cover group-hover:scale-105 transition-transform"
          />
        ) : (
          <BookOpen className="w-20 h-20 text-white/60" />
        )}

        {/* Heart button */}
        <button
          onClick={handleFavClick}
          className="absolute top-3 right-3 z-10 w-9 h-9 rounded-full bg-white/95 backdrop-blur flex items-center justify-center hover:scale-110 transition-all shadow"
          aria-label="Sevimliga qo'shish"
        >
          <Heart
            className={`w-4 h-4 transition-colors ${
              favCheck?.isFavorite ? "fill-red-500 text-red-500" : "text-navy"
            }`}
            strokeWidth={2.2}
          />
        </button>

        {book.isFeatured && (
          <span className="absolute top-3 left-3 bg-cream text-navy text-[10px] font-bold uppercase tracking-wider px-2 py-1 rounded-full">
            ⭐ Tanlangan
          </span>
        )}
        {hasDiscount && (
          <span className="absolute bottom-3 left-3 bg-red-500 text-white text-xs font-bold px-2 py-1 rounded-full">
            -{Math.round((1 - book.discountPrice! / book.price) * 100)}%
          </span>
        )}
      </div>

      {/* Info */}
      <div className="p-4">
        <p className="text-xs text-warm-light mb-1">{book.nashriyotName}</p>
        <h3 className="font-display font-bold text-sm leading-snug mb-2 line-clamp-2 min-h-[2.5em]">
          {book.title}
        </h3>
        {book.author && (
          <p className="text-xs text-warm-gray mb-3">{book.author}</p>
        )}

        <div className="flex items-center justify-between">
          <div>
            {hasDiscount ? (
              <>
                <div className="font-bold text-orange text-base">
                  {formatMoney(book.discountPrice!)}
                </div>
                <div className="text-xs text-warm-light line-through">
                  {formatMoney(book.price)}
                </div>
              </>
            ) : (
              <div className="font-bold text-navy text-base">
                {formatMoney(book.price)}
              </div>
            )}
          </div>
          {book.rating > 0 && (
            <div className="flex items-center gap-1 text-xs text-warm-gray">
              <Star className="w-3 h-3 fill-yellow-400 text-yellow-400" />
              <span>{book.rating.toFixed(1)}</span>
            </div>
          )}
        </div>

        {!book.isAvailable && (
          <div className="mt-2 text-xs text-red-500 font-medium">❌ Tugagan</div>
        )}
      </div>
    </Link>
  );
}

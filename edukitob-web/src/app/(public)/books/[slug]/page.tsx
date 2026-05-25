"use client";

import { use, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { booksApi, cartApi, recommendationsApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatMoney } from "@/lib/utils";
import { imageUrl } from "@/lib/imageUrl";
import { BookOpen, Star, Package, Calendar, FileText, Building2, Tag, ShoppingCart, MessageCircle } from "lucide-react";
import { BookCard } from "@/components/book/BookCard";
import { BookReviews } from "@/components/book/BookReviews";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { toast } from "sonner";

export default function BookDetailPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = use(params);
  const router = useRouter();
  const queryClient = useQueryClient();
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);

  const { data: book, isLoading } = useQuery({
    queryKey: ["book", slug],
    queryFn: () => booksApi.getBySlug(slug),
  });

  // Track view (faqat user kirgan bo'lsa)
  useEffect(() => {
    if (book?.id && isAuthenticated) {
      recommendationsApi.trackView(book.id);
    }
  }, [book?.id, isAuthenticated]);

  // Related books
  const { data: related } = useQuery({
    queryKey: ["related", book?.id],
    queryFn: () => recommendationsApi.related(book!.id, 6),
    enabled: !!book?.id,
  });

  const addToCart = useMutation({
    mutationFn: () => cartApi.add(book!.id, 1),
    onSuccess: () => {
      toast.success("Savatga qo'shildi!");
      queryClient.invalidateQueries({ queryKey: ["cart"] });
    },
    onError: () => toast.error("Xato yuz berdi"),
  });

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!book) {
    return <div className="text-center py-20 text-red-500">Kitob topilmadi</div>;
  }

  const hasDiscount = book.discountPrice && book.discountPrice < book.price;

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <nav className="text-sm text-warm-gray mb-6">
        <Link href="/" className="hover:text-orange">Bosh sahifa</Link>
        <span className="mx-2">/</span>
        <Link href="/catalog" className="hover:text-orange">Kitoblar</Link>
        <span className="mx-2">/</span>
        <span className="text-navy">{book.title}</span>
      </nav>

      <div className="grid lg:grid-cols-2 gap-10">
        {/* Cover */}
        <div className="bg-gradient-to-br from-orange/80 to-orange-dark rounded-3xl aspect-[3/4] max-w-md mx-auto w-full flex items-center justify-center overflow-hidden">
          {book.coverImageUrl ? (
            // eslint-disable-next-line @next/next/no-img-element
            <img src={imageUrl(book.coverImageUrl)} alt={book.title} className="w-full h-full object-cover" />
          ) : (
            <BookOpen className="w-32 h-32 text-white/60" />
          )}
        </div>

        {/* Info */}
        <div>
          <div className="flex items-center gap-2 mb-3">
            <span className="text-sm text-warm-gray">{book.nashriyotName}</span>
            <span className="text-warm-light">·</span>
            <Link
              href={`/catalog?categoryId=${book.categoryId}`}
              className="text-sm text-orange hover:underline"
            >
              {book.categoryName}
            </Link>
          </div>

          <h1 className="font-display font-bold text-4xl lg:text-5xl text-navy mb-3 leading-tight">
            {book.title}
          </h1>
          {book.author && (
            <p className="text-lg text-warm-gray mb-6">✍️ {book.author}</p>
          )}

          {book.rating > 0 && (
            <div className="flex items-center gap-2 mb-6">
              <div className="flex">
                {[1,2,3,4,5].map((i) => (
                  <Star key={i} className={`w-5 h-5 ${i <= Math.round(book.rating) ? "fill-yellow-400 text-yellow-400" : "text-warm-light"}`} />
                ))}
              </div>
              <span className="font-semibold text-navy">{book.rating.toFixed(1)}</span>
              <span className="text-sm text-warm-gray">({book.reviewCount} sharh)</span>
            </div>
          )}

          {/* Price */}
          <div className="bg-white rounded-2xl p-6 mb-6 border border-[var(--border)]">
            <div className="flex items-end gap-4 mb-4">
              {hasDiscount ? (
                <>
                  <div className="font-display font-bold text-4xl text-orange">
                    {formatMoney(book.discountPrice!)}
                  </div>
                  <div className="text-xl text-warm-light line-through">
                    {formatMoney(book.price)}
                  </div>
                  <span className="bg-red-500 text-white text-sm font-bold px-2 py-1 rounded-full">
                    -{Math.round((1 - book.discountPrice! / book.price) * 100)}%
                  </span>
                </>
              ) : (
                <div className="font-display font-bold text-4xl text-navy">
                  {formatMoney(book.price)}
                </div>
              )}
            </div>

            <div className="flex items-center gap-2 mb-4 text-sm">
              <Package className="w-4 h-4 text-warm-gray" />
              {book.stockQuantity > 0 ? (
                <span className="text-green-600">
                  ✓ Mavjud — {book.stockQuantity} ta
                </span>
              ) : (
                <span className="text-red-500">❌ Tugagan</span>
              )}
            </div>

            {book.isAvailable && book.stockQuantity > 0 ? (
              <button
                onClick={() => {
                  if (!isAuthenticated) {
                    toast.info("Avval tizimga kiring");
                    router.push("/login?from=" + encodeURIComponent(`/books/${book.slug}`));
                    return;
                  }
                  addToCart.mutate();
                }}
                disabled={addToCart.isPending}
                className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold transition-colors disabled:opacity-50"
              >
                <ShoppingCart className="w-5 h-5" />
                Savatga qo&apos;shish
              </button>
            ) : (
              <a
                href="https://t.me/EduKitob_uz_bot"
                target="_blank"
                className="w-full inline-flex items-center justify-center gap-2 bg-cream-deep text-navy px-6 py-3.5 rounded-2xl font-semibold"
              >
                <MessageCircle className="w-5 h-5" />
                Telegram bot orqali so&apos;rang
              </a>
            )}
          </div>

          {/* Meta */}
          <div className="grid grid-cols-2 gap-4 mb-6">
            <div className="flex items-center gap-2 text-sm">
              <Building2 className="w-4 h-4 text-warm-gray" />
              <span className="text-warm-gray">Nashriyot:</span>
              <span className="font-semibold">{book.nashriyotName}</span>
            </div>
            {book.publishedYear && (
              <div className="flex items-center gap-2 text-sm">
                <Calendar className="w-4 h-4 text-warm-gray" />
                <span className="text-warm-gray">Yili:</span>
                <span className="font-semibold">{book.publishedYear}</span>
              </div>
            )}
            {book.pageCount && (
              <div className="flex items-center gap-2 text-sm">
                <FileText className="w-4 h-4 text-warm-gray" />
                <span className="text-warm-gray">Sahifa:</span>
                <span className="font-semibold">{book.pageCount}</span>
              </div>
            )}
            {book.isbn && (
              <div className="flex items-center gap-2 text-sm">
                <Tag className="w-4 h-4 text-warm-gray" />
                <span className="text-warm-gray">ISBN:</span>
                <span className="font-mono text-xs">{book.isbn}</span>
              </div>
            )}
          </div>

          {book.description && (
            <div className="card">
              <h3 className="font-display font-bold text-xl mb-3">Tavsifi</h3>
              <p className="text-warm-gray leading-relaxed whitespace-pre-line">
                {book.description}
              </p>
            </div>
          )}
        </div>
      </div>

      {/* Related books */}
      {related && related.length > 0 && (
        <section className="mt-16">
          <h2 className="font-display font-bold text-2xl sm:text-3xl text-navy mb-6">
            📚 Tegishli kitoblar
          </h2>
          <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-6 gap-4 sm:gap-6">
            {related.map((b) => (
              <BookCard key={b.id} book={b} />
            ))}
          </div>
        </section>
      )}

      {/* Reviews */}
      <BookReviews bookId={book.id} />
    </div>
  );
}

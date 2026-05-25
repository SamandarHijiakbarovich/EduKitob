"use client";

import { useEffect } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { wishlistApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { BookCard } from "@/components/book/BookCard";
import { Heart, BookOpen } from "lucide-react";

export default function WishlistPage() {
  const router = useRouter();
  const { isAuthenticated, isLoading } = useAuthStore();

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/wishlist");
  }, [isAuthenticated, isLoading, router]);

  const { data, isLoading: wlLoading } = useQuery({
    queryKey: ["wishlist", "my"],
    queryFn: () => wishlistApi.getMy(),
    enabled: isAuthenticated,
  });

  if (wlLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <div className="flex items-center gap-3 mb-8">
        <Heart className="w-8 h-8 text-red-500 fill-red-500" />
        <h1 className="font-display font-bold text-4xl text-navy">
          Sevimli kitoblar
        </h1>
      </div>

      {!data || data.items.length === 0 ? (
        <div className="text-center py-20 card">
          <Heart className="w-20 h-20 text-warm-light mx-auto mb-6" />
          <h2 className="font-display font-bold text-2xl mb-3">
            Sevimlilar bo&apos;sh
          </h2>
          <p className="text-warm-gray mb-6">
            Yoqtirgan kitoblaringizni ❤️ tugmasi orqali shu yerga qo&apos;shing
          </p>
          <Link
            href="/catalog"
            className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3 rounded-2xl font-semibold transition-colors"
          >
            <BookOpen className="w-4 h-4" />
            Kitoblarni ko&apos;rish
          </Link>
        </div>
      ) : (
        <>
          <p className="text-sm text-warm-gray mb-4">
            Jami: <span className="font-semibold text-navy">{data.totalCount}</span> ta kitob
          </p>
          <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4 sm:gap-6">
            {data.items.map((item) => (
              <BookCard key={item.id} book={item.book as any} />
            ))}
          </div>
        </>
      )}
    </div>
  );
}

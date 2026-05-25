"use client";

import { Suspense, useState } from "react";
import { useSearchParams } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { booksApi, categoriesApi } from "@/lib/api";
import { BookCard } from "@/components/book/BookCard";
import { Search, SlidersHorizontal } from "lucide-react";

function CatalogContent() {
  const params = useSearchParams();
  const initialCategoryId = params.get("categoryId") ?? undefined;

  const [search, setSearch] = useState("");
  const [categoryId, setCategoryId] = useState<string | undefined>(initialCategoryId);
  const [sortBy, setSortBy] = useState("createdAt");
  const [page, setPage] = useState(1);

  const { data: categories } = useQuery({
    queryKey: ["categories"],
    queryFn: () => categoriesApi.list(),
  });

  const { data, isLoading } = useQuery({
    queryKey: ["books", { search, categoryId, sortBy, page }],
    queryFn: () => booksApi.list({ search, categoryId, sortBy, page, pageSize: 20 }),
  });

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <h1 className="font-display font-bold text-4xl sm:text-5xl text-navy mb-8">
        Kitoblar
      </h1>

      {/* Filters */}
      <div className="bg-white rounded-2xl border border-[var(--border)] p-4 mb-6 flex flex-wrap gap-3">
        <div className="flex-1 min-w-[240px] relative">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-warm-light" />
          <input
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            placeholder="Kitob nomi yoki muallif..."
            className="w-full pl-10 pr-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
          />
        </div>

        <select
          value={categoryId ?? ""}
          onChange={(e) => { setCategoryId(e.target.value || undefined); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
        >
          <option value="">Barcha kategoriyalar</option>
          {categories?.map((c) => (
            <option key={c.id} value={c.id}>{c.name}</option>
          ))}
        </select>

        <select
          value={sortBy}
          onChange={(e) => { setSortBy(e.target.value); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
        >
          <option value="createdAt">Eng yangi</option>
          <option value="price">Narx</option>
          <option value="rating">Reyting</option>
          <option value="title">Nomi bo&apos;yicha</option>
        </select>
      </div>

      {/* Results */}
      {isLoading ? (
        <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>
      ) : !data || data.items.length === 0 ? (
        <div className="text-center py-20">
          <p className="text-warm-gray text-lg">❌ Kitoblar topilmadi</p>
        </div>
      ) : (
        <>
          <p className="text-sm text-warm-gray mb-4">
            Jami: <span className="font-semibold text-navy">{data.totalCount}</span> ta kitob
          </p>
          <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4 sm:gap-6">
            {data.items.map((book) => (
              <BookCard key={book.id} book={book} />
            ))}
          </div>

          {/* Pagination */}
          {data.totalPages > 1 && (
            <div className="flex justify-center gap-2 mt-10">
              <button
                disabled={!data.hasPreviousPage}
                onClick={() => setPage(page - 1)}
                className="px-4 py-2 rounded-xl bg-white border border-[var(--border)] disabled:opacity-40 hover:bg-cream-deep transition-colors text-sm"
              >
                ← Oldingi
              </button>
              <span className="px-4 py-2 text-sm text-warm-gray">
                {data.page} / {data.totalPages}
              </span>
              <button
                disabled={!data.hasNextPage}
                onClick={() => setPage(page + 1)}
                className="px-4 py-2 rounded-xl bg-white border border-[var(--border)] disabled:opacity-40 hover:bg-cream-deep transition-colors text-sm"
              >
                Keyingi →
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
}

export default function CatalogPage() {
  return (
    <Suspense fallback={<div className="text-center py-20">Yuklanmoqda...</div>}>
      <CatalogContent />
    </Suspense>
  );
}

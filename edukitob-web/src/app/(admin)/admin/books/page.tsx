"use client";

import Link from "next/link";
import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { booksApi, adminApi } from "@/lib/api";
import { formatMoney } from "@/lib/utils";
import { imageUrl } from "@/lib/imageUrl";
import { Plus, Search, Pencil, Trash2, BookOpen } from "lucide-react";
import { toast } from "sonner";

export default function AdminBooksPage() {
  const qc = useQueryClient();
  const [search, setSearch] = useState("");
  const [page, setPage] = useState(1);

  const { data, isLoading } = useQuery({
    queryKey: ["admin", "books", { search, page }],
    queryFn: () => booksApi.list({ search, page, pageSize: 20 }),
  });

  const del = useMutation({
    mutationFn: (id: string) => adminApi.deleteBook(id),
    onSuccess: () => {
      toast.success("O'chirildi");
      qc.invalidateQueries({ queryKey: ["admin", "books"] });
    },
    onError: () => toast.error("Xato"),
  });

  return (
    <div className="p-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="font-display font-bold text-3xl text-navy">Kitoblar</h1>
        <Link
          href="/admin/books/new"
          className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-4 py-2.5 rounded-xl text-sm font-semibold"
        >
          <Plus className="w-4 h-4" /> Yangi kitob
        </Link>
      </div>

      <div className="bg-white rounded-2xl p-4 mb-4 border border-[var(--border)]">
        <div className="relative max-w-md">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-warm-light" />
          <input
            value={search}
            onChange={(e) => { setSearch(e.target.value); setPage(1); }}
            placeholder="Qidirish..."
            className="w-full pl-10 pr-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
          />
        </div>
      </div>

      <div className="bg-white rounded-2xl border border-[var(--border)] overflow-hidden">
        {isLoading ? (
          <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>
        ) : !data || data.items.length === 0 ? (
          <div className="text-center py-20 text-warm-gray">Kitoblar yo&apos;q</div>
        ) : (
          <table className="w-full">
            <thead className="bg-cream-deep text-left text-xs uppercase tracking-wider text-warm-gray">
              <tr>
                <th className="px-4 py-3">Kitob</th>
                <th className="px-4 py-3">Nashriyot</th>
                <th className="px-4 py-3">Kategoriya</th>
                <th className="px-4 py-3 text-right">Narx</th>
                <th className="px-4 py-3 text-right">Zaxira</th>
                <th className="px-4 py-3 text-right">Amallar</th>
              </tr>
            </thead>
            <tbody className="text-sm">
              {data.items.map((b) => (
                <tr key={b.id} className="border-t border-[var(--border)] hover:bg-cream-soft">
                  <td className="px-4 py-3">
                    <div className="flex items-center gap-3">
                      <div className="w-10 h-14 rounded bg-gradient-to-br from-orange/80 to-orange-dark flex items-center justify-center flex-shrink-0">
                        {b.coverImageUrl ? (
                          // eslint-disable-next-line @next/next/no-img-element
                          <img src={imageUrl(b.coverImageUrl)} alt="" className="w-full h-full object-cover rounded" />
                        ) : (
                          <BookOpen className="w-4 h-4 text-white/80" />
                        )}
                      </div>
                      <div>
                        <p className="font-medium">{b.title}</p>
                        <p className="text-xs text-warm-gray">{b.author}</p>
                      </div>
                    </div>
                  </td>
                  <td className="px-4 py-3 text-warm-gray">{b.nashriyotName}</td>
                  <td className="px-4 py-3 text-warm-gray">{b.categoryName}</td>
                  <td className="px-4 py-3 text-right font-medium">
                    {b.discountPrice ? (
                      <>
                        <div className="text-orange">{formatMoney(b.discountPrice)}</div>
                        <div className="text-xs text-warm-light line-through">{formatMoney(b.price)}</div>
                      </>
                    ) : (
                      formatMoney(b.price)
                    )}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <span className={b.stockQuantity === 0 ? "text-red-500" : ""}>
                      {b.stockQuantity}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-right">
                    <div className="inline-flex items-center gap-1">
                      <Link
                        href={`/admin/books/${b.id}`}
                        className="p-1.5 rounded hover:bg-cream-deep"
                        title="Tahrirlash"
                      >
                        <Pencil className="w-4 h-4 text-warm-gray" />
                      </Link>
                      <button
                        onClick={() => {
                          if (confirm(`'${b.title}' o'chirilsinmi?`)) del.mutate(b.id);
                        }}
                        className="p-1.5 rounded hover:bg-red-50"
                        title="O'chirish"
                      >
                        <Trash2 className="w-4 h-4 text-red-500" />
                      </button>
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
              Jami: <span className="font-semibold">{data.totalCount}</span> ta
            </p>
            <div className="flex gap-2">
              <button
                disabled={!data.hasPreviousPage}
                onClick={() => setPage(page - 1)}
                className="px-3 py-1.5 rounded-lg border disabled:opacity-40 text-sm"
              >
                ←
              </button>
              <span className="text-sm self-center">{data.page} / {data.totalPages}</span>
              <button
                disabled={!data.hasNextPage}
                onClick={() => setPage(page + 1)}
                className="px-3 py-1.5 rounded-lg border disabled:opacity-40 text-sm"
              >
                →
              </button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

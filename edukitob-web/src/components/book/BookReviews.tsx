"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { reviewsApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { formatDate } from "@/lib/utils";
import { Star, MessageSquare, Loader2, Trash2 } from "lucide-react";
import { toast } from "sonner";

export function BookReviews({ bookId }: { bookId: string }) {
  const qc = useQueryClient();
  const { isAuthenticated, user } = useAuthStore();

  const { data, isLoading } = useQuery({
    queryKey: ["reviews", bookId],
    queryFn: () => reviewsApi.getByBook(bookId),
  });

  const [showForm, setShowForm] = useState(false);
  const [rating, setRating] = useState(5);
  const [comment, setComment] = useState("");
  const [hoverRating, setHoverRating] = useState(0);

  const createReview = useMutation({
    mutationFn: () => reviewsApi.create(bookId, rating, comment || undefined),
    onSuccess: () => {
      toast.success("Sharhingiz qoldirildi!");
      setShowForm(false);
      setComment("");
      setRating(5);
      qc.invalidateQueries({ queryKey: ["reviews", bookId] });
      qc.invalidateQueries({ queryKey: ["book"] });
    },
    onError: (e: any) =>
      toast.error(e?.response?.data?.error || "Sharh qoldirib bo'lmadi"),
  });

  const deleteReview = useMutation({
    mutationFn: (id: string) => reviewsApi.delete(id),
    onSuccess: () => {
      toast.success("O'chirildi");
      qc.invalidateQueries({ queryKey: ["reviews", bookId] });
    },
  });

  const myReview = data?.items.find((r) => r.userName === user?.fullName);

  if (isLoading) {
    return <div className="text-warm-gray text-sm">Yuklanmoqda...</div>;
  }

  return (
    <div className="card mt-8">
      <div className="flex items-start justify-between mb-6 flex-wrap gap-3">
        <div>
          <h3 className="font-display font-bold text-2xl text-navy flex items-center gap-2">
            <MessageSquare className="w-6 h-6 text-orange" />
            Sharhlar
          </h3>
          {data && data.count > 0 && (
            <div className="flex items-center gap-2 mt-2">
              <div className="flex">
                {[1, 2, 3, 4, 5].map((i) => (
                  <Star
                    key={i}
                    className={`w-4 h-4 ${
                      i <= Math.round(data.averageRating)
                        ? "fill-yellow-400 text-yellow-400"
                        : "text-warm-light"
                    }`}
                  />
                ))}
              </div>
              <span className="font-semibold text-navy">
                {data.averageRating.toFixed(1)}
              </span>
              <span className="text-sm text-warm-gray">({data.count} sharh)</span>
            </div>
          )}
        </div>

        {isAuthenticated && !myReview && !showForm && (
          <button
            onClick={() => setShowForm(true)}
            className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-4 py-2.5 rounded-xl text-sm font-semibold"
          >
            ✍️ Sharh qoldirish
          </button>
        )}
      </div>

      {/* Add review form */}
      {showForm && (
        <div className="bg-cream-soft rounded-2xl p-4 mb-6 border border-orange/20">
          <p className="font-semibold mb-3">Kitobni baholang:</p>

          {/* Star rating */}
          <div className="flex gap-1 mb-4">
            {[1, 2, 3, 4, 5].map((i) => (
              <button
                key={i}
                type="button"
                onClick={() => setRating(i)}
                onMouseEnter={() => setHoverRating(i)}
                onMouseLeave={() => setHoverRating(0)}
                className="hover:scale-110 transition-transform"
              >
                <Star
                  className={`w-8 h-8 ${
                    i <= (hoverRating || rating)
                      ? "fill-yellow-400 text-yellow-400"
                      : "text-warm-light"
                  }`}
                />
              </button>
            ))}
            <span className="ml-2 self-center font-bold text-orange">{rating}/5</span>
          </div>

          <textarea
            value={comment}
            onChange={(e) => setComment(e.target.value)}
            placeholder="Sharhingizni yozing (ixtiyoriy)..."
            rows={3}
            maxLength={1000}
            className="w-full px-4 py-3 bg-white rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30 mb-3"
          />

          <div className="flex gap-2">
            <button
              onClick={() => createReview.mutate()}
              disabled={createReview.isPending}
              className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-4 py-2 rounded-xl text-sm font-semibold disabled:opacity-50"
            >
              {createReview.isPending && <Loader2 className="w-4 h-4 animate-spin" />}
              Yuborish
            </button>
            <button
              onClick={() => setShowForm(false)}
              className="px-4 py-2 rounded-xl text-sm font-medium text-warm-gray hover:bg-cream-deep"
            >
              Bekor qilish
            </button>
          </div>

          <p className="text-xs text-warm-light mt-3">
            💡 Kitobni sotib olgan bo&apos;lsangiz sharhingiz darhol ko&apos;rinadi.
            Aks holda admin tasdig&apos;idan keyin paydo bo&apos;ladi.
          </p>
        </div>
      )}

      {/* Not authenticated message */}
      {!isAuthenticated && (
        <div className="bg-cream-deep rounded-xl p-4 mb-6 text-sm text-warm-gray">
          🔒 Sharh qoldirish uchun{" "}
          <a href="/login" className="text-orange font-semibold hover:underline">
            tizimga kiring
          </a>
        </div>
      )}

      {/* Reviews list */}
      {!data || data.items.length === 0 ? (
        <div className="text-center py-10 text-warm-gray">
          <MessageSquare className="w-12 h-12 mx-auto mb-3 opacity-30" />
          <p>Hali sharhlar yo&apos;q. Birinchi bo&apos;ling!</p>
        </div>
      ) : (
        <div className="space-y-4">
          {data.items.map((r) => {
            const isMine = r.userName === user?.fullName;
            return (
              <div
                key={r.id}
                className={`pb-4 border-b border-[var(--border-subtle)] last:border-0 ${
                  isMine ? "bg-orange/5 -mx-4 px-4 py-3 rounded-xl" : ""
                }`}
              >
                <div className="flex items-start justify-between gap-3 mb-2 flex-wrap">
                  <div>
                    <div className="flex items-center gap-2">
                      <div className="w-9 h-9 rounded-full bg-orange/10 text-orange flex items-center justify-center font-semibold text-sm">
                        {r.userName.charAt(0).toUpperCase()}
                      </div>
                      <div>
                        <p className="font-semibold text-navy text-sm">
                          {r.userName}
                          {isMine && <span className="text-xs text-orange ml-1">(siz)</span>}
                        </p>
                        <p className="text-xs text-warm-light">{formatDate(r.createdAt)}</p>
                      </div>
                    </div>
                  </div>
                  <div className="flex items-center gap-1">
                    {[1, 2, 3, 4, 5].map((i) => (
                      <Star
                        key={i}
                        className={`w-4 h-4 ${
                          i <= r.rating
                            ? "fill-yellow-400 text-yellow-400"
                            : "text-warm-light"
                        }`}
                      />
                    ))}
                    {isMine && (
                      <button
                        onClick={() => {
                          if (confirm("Sharhni o'chirasizmi?")) deleteReview.mutate(r.id);
                        }}
                        className="ml-2 text-warm-light hover:text-red-500"
                        title="O'chirish"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    )}
                  </div>
                </div>
                {r.comment && (
                  <p className="text-sm text-navy leading-relaxed ml-11">{r.comment}</p>
                )}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}

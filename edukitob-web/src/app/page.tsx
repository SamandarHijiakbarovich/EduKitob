"use client";

import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { booksApi, categoriesApi, nashriyotlarApi, recommendationsApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { useT } from "@/store/i18n";
import { BookCard } from "@/components/book/BookCard";
import { ArrowRight, BookOpen, Truck, ShieldCheck, MessageCircle, Star, MapPin, CheckCircle2, History } from "lucide-react";

export default function HomePage() {
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);
  const t = useT();

  const { data: featured } = useQuery({
    queryKey: ["books", "featured"],
    queryFn: () => booksApi.featured(8),
  });

  const { data: categories } = useQuery({
    queryKey: ["categories"],
    queryFn: () => categoriesApi.list(),
  });

  const { data: nashriyotlar } = useQuery({
    queryKey: ["nashriyotlar"],
    queryFn: () => nashriyotlarApi.list(),
  });

  // So'nggi ko'rilgan (faqat user kirgan bo'lsa)
  const { data: recentlyViewed } = useQuery({
    queryKey: ["recently-viewed"],
    queryFn: () => recommendationsApi.recentlyViewed(6),
    enabled: isAuthenticated,
  });

  return (
    <div>
      {/* HERO */}
      <section className="bg-gradient-to-br from-cream via-cream-soft to-cream-deep py-14 sm:py-20 lg:py-28">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="max-w-3xl">
            {/* Inviting badge — ustozlarga */}
            <div className="inline-flex items-center gap-2 bg-white px-3 sm:px-4 py-1.5 sm:py-2 rounded-full text-[10px] sm:text-xs font-semibold uppercase tracking-wider text-orange border border-orange/20 mb-4 sm:mb-6 shadow-sm">
              <span className="w-2 h-2 bg-orange rounded-full animate-pulse" />
              <span>{t("home.heroBadge")}</span>
            </div>

            <h1 className="font-display font-bold text-4xl sm:text-6xl lg:text-7xl leading-[1.05] tracking-tight text-navy mb-4 sm:mb-6">
              {t("home.heroTitle1")}
              <br />
              <span className="text-orange">{t("home.heroTitle2")}</span>
            </h1>

            <p className="text-base sm:text-xl text-warm-gray max-w-2xl mb-3 leading-relaxed">
              {t("home.heroDesc")}
            </p>

            <p className="inline-block text-sm sm:text-base font-medium text-navy bg-white/60 backdrop-blur px-4 py-2.5 rounded-2xl border border-orange/20 mb-6 sm:mb-8">
              👋 {t("home.heroGreeting")}
            </p>

            <div className="flex flex-col sm:flex-row gap-3">
              <Link
                href="/catalog"
                className="inline-flex items-center justify-center gap-2 bg-navy text-cream px-5 sm:px-6 py-3.5 rounded-2xl font-semibold hover:bg-navy-soft transition-colors"
              >
                {t("home.viewBooks")}
                <ArrowRight className="w-4 h-4" />
              </Link>
              <a
                href="https://t.me/EduKitob_uz_bot"
                target="_blank"
                className="inline-flex items-center justify-center gap-2 bg-white text-navy px-5 sm:px-6 py-3.5 rounded-2xl font-semibold border border-[var(--border-subtle)] hover:bg-cream-deep transition-colors"
              >
                <MessageCircle className="w-4 h-4" />
                {t("home.telegramBot")}
              </a>
            </div>
          </div>
        </div>
      </section>

      {/* FEATURES */}
      <section className="py-16 lg:py-20">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="grid md:grid-cols-3 gap-6">
            {[
              { icon: BookOpen, title: t("home.featureAllPublishers"), desc: t("home.featureAllPublishersDesc") },
              { icon: Truck, title: t("home.featureFastDelivery"), desc: t("home.featureFastDeliveryDesc") },
              { icon: ShieldCheck, title: t("home.featureOriginal"), desc: t("home.featureOriginalDesc") },
            ].map((f) => (
              <div key={f.title} className="card hover:shadow-md transition-shadow">
                <div className="w-12 h-12 rounded-xl bg-cream-deep flex items-center justify-center mb-4">
                  <f.icon className="w-6 h-6 text-orange" />
                </div>
                <h3 className="font-display font-bold text-xl mb-2">{f.title}</h3>
                <p className="text-warm-gray text-sm leading-relaxed">{f.desc}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* CATEGORIES */}
      {categories && categories.length > 0 && (
        <section className="py-12 lg:py-16">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <h2 className="font-display font-bold text-3xl sm:text-4xl text-navy mb-8">
              {t("home.categories")}
            </h2>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-4">
              {categories.slice(0, 8).map((cat) => (
                <Link
                  key={cat.id}
                  href={`/catalog?categoryId=${cat.id}`}
                  className="card hover:bg-navy hover:text-cream hover:border-navy transition-all group"
                >
                  <div className="font-display font-bold text-lg group-hover:text-orange transition-colors">
                    {cat.name}
                  </div>
                </Link>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* RECENTLY VIEWED — faqat user uchun */}
      {isAuthenticated && recentlyViewed && recentlyViewed.length > 0 && (
        <section className="py-12 lg:py-16">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex items-end justify-between mb-8">
              <h2 className="font-display font-bold text-3xl sm:text-4xl text-navy flex items-center gap-3">
                <History className="w-7 h-7 text-orange" />
                {t("home.recentlyViewed")}
              </h2>
            </div>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 xl:grid-cols-6 gap-4 sm:gap-6">
              {recentlyViewed.map((book) => (
                <BookCard key={book.id} book={book} />
              ))}
            </div>
          </div>
        </section>
      )}

      {/* FEATURED BOOKS */}
      {featured && featured.length > 0 && (
        <section className="py-12 lg:py-16">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex items-end justify-between mb-8">
              <h2 className="font-display font-bold text-3xl sm:text-4xl text-navy">
                {t("home.featuredBooks")}
              </h2>
              <Link
                href="/catalog"
                className="text-sm font-semibold text-orange hover:underline flex items-center gap-1"
              >
                {t("home.allBooks")} <ArrowRight className="w-4 h-4" />
              </Link>
            </div>
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-4 sm:gap-6">
              {featured.map((book) => (
                <BookCard key={book.id} book={book} />
              ))}
            </div>
          </div>
        </section>
      )}

      {/* CTA */}
      <section className="py-16 lg:py-20">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="bg-navy text-cream rounded-3xl p-10 lg:p-16 text-center">
            <h2 className="font-display font-bold text-3xl sm:text-5xl mb-4">
              {t("home.ctaTitle")}
            </h2>
            <p className="text-warm-light text-lg max-w-2xl mx-auto mb-8">
              {t("home.ctaDesc")}
            </p>
            <a
              href="https://t.me/EduKitob_uz_bot"
              target="_blank"
              className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-8 py-4 rounded-2xl font-semibold transition-colors"
            >
              <MessageCircle className="w-5 h-5" />
              {t("home.ctaButton")}
            </a>
          </div>
        </div>
      </section>
    </div>
  );
}

"use client";

import { use } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { courierApi } from "@/lib/api";
import { formatDateTime } from "@/lib/utils";
import {
  ArrowLeft,
  Check,
  Package,
  Truck,
  Home,
  RefreshCw,
  Clock,
  AlertCircle,
} from "lucide-react";

// Status progress sxemasi
const STEPS = [
  { key: "Yangi", label: "Yangi", icon: Clock, color: "blue" },
  { key: "Tasdiqlangan", label: "Tasdiqlangan", icon: Check, color: "purple" },
  { key: "Yig_ilmoqda", label: "Yig'ilmoqda", icon: Package, color: "amber" },
  { key: "YetkazilmOqda", label: "Yetkazilmoqda", icon: Truck, color: "orange" },
  { key: "Yetkazildi", label: "Yetkazildi", icon: Home, color: "green" },
] as const;

const COLOR_MAP: Record<string, { bg: string; text: string; ring: string }> = {
  blue:   { bg: "bg-blue-500",   text: "text-blue-500",   ring: "ring-blue-200" },
  purple: { bg: "bg-purple-500", text: "text-purple-500", ring: "ring-purple-200" },
  amber:  { bg: "bg-amber-500",  text: "text-amber-500",  ring: "ring-amber-200" },
  orange: { bg: "bg-orange",     text: "text-orange",     ring: "ring-orange/30" },
  green:  { bg: "bg-green-500",  text: "text-green-500",  ring: "ring-green-200" },
  red:    { bg: "bg-red-500",    text: "text-red-500",    ring: "ring-red-200" },
};

export default function TrackingPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);

  const { data, isLoading, refetch, isFetching } = useQuery({
    queryKey: ["tracking", id],
    queryFn: () => courierApi.track(id),
    refetchInterval: 60_000, // har minutda yangilash
  });

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!data) {
    return <div className="text-center py-20 text-red-500">Buyurtma topilmadi</div>;
  }

  const isCanceled = data.status === "Bekor_qilindi";
  const isReturned = data.status === "Qaytarildi";
  const currentStepIndex = STEPS.findIndex((s) => s.key === data.status);

  return (
    <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <Link
        href={`/orders/${id}`}
        className="inline-flex items-center gap-2 text-sm text-warm-gray hover:text-orange mb-6"
      >
        <ArrowLeft className="w-4 h-4" /> Buyurtmaga qaytish
      </Link>

      <div className="flex items-start justify-between gap-4 mb-6 flex-wrap">
        <div>
          <h1 className="font-display font-bold text-3xl sm:text-4xl text-navy mb-1">
            Buyurtma tracking
          </h1>
          <p className="text-warm-gray text-sm">
            №{" "}
            <span className="font-mono font-semibold text-navy">{data.orderNumber}</span>
            {data.trackingNumber && (
              <>
                {" · "}
                Kuryer kod:{" "}
                <span className="font-mono font-semibold text-orange">
                  {data.trackingNumber}
                </span>
              </>
            )}
          </p>
        </div>
        <button
          onClick={() => refetch()}
          disabled={isFetching}
          className="inline-flex items-center gap-2 bg-white px-4 py-2 rounded-xl text-sm font-medium border border-[var(--border-subtle)] hover:bg-cream-deep disabled:opacity-50"
        >
          <RefreshCw className={`w-4 h-4 ${isFetching ? "animate-spin" : ""}`} />
          Yangilash
        </button>
      </div>

      {/* Cancelled */}
      {isCanceled && (
        <div className="card border-red-200 bg-red-50 mb-6">
          <div className="flex items-center gap-3">
            <AlertCircle className="w-6 h-6 text-red-500 flex-shrink-0" />
            <div>
              <h3 className="font-bold text-red-700">Buyurtma bekor qilindi</h3>
              <p className="text-sm text-red-600">Yetkazib berish to'xtatildi</p>
            </div>
          </div>
        </div>
      )}

      {/* Progress bar */}
      {!isCanceled && !isReturned && (
        <div className="card mb-6">
          <div className="relative">
            {/* Connector line */}
            <div className="absolute top-6 left-0 right-0 h-1 bg-cream-deep -z-0" />
            <div
              className="absolute top-6 left-0 h-1 bg-orange transition-all duration-700 -z-0"
              style={{
                width:
                  currentStepIndex < 0
                    ? "0%"
                    : `${(currentStepIndex / (STEPS.length - 1)) * 100}%`,
              }}
            />

            {/* Steps */}
            <div className="relative grid grid-cols-5 gap-2">
              {STEPS.map((step, idx) => {
                const Icon = step.icon;
                const isActive = idx <= currentStepIndex;
                const isCurrent = idx === currentStepIndex;
                const c = COLOR_MAP[step.color];

                return (
                  <div key={step.key} className="flex flex-col items-center text-center">
                    <div
                      className={`relative w-12 h-12 rounded-full flex items-center justify-center transition-all ${
                        isActive
                          ? `${c.bg} text-white ring-4 ${c.ring}`
                          : "bg-cream-deep text-warm-light"
                      } ${isCurrent ? "scale-110" : ""}`}
                    >
                      <Icon className="w-5 h-5" />
                      {isCurrent && (
                        <span className={`absolute inset-0 rounded-full ${c.bg} opacity-40 animate-ping`} />
                      )}
                    </div>
                    <div
                      className={`mt-2 text-[10px] sm:text-xs font-medium leading-tight ${
                        isActive ? "text-navy" : "text-warm-light"
                      }`}
                    >
                      {step.label}
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          {/* Live status banner */}
          {data.liveStatus && (
            <div className="mt-6 p-4 bg-cream-deep rounded-xl flex items-center gap-3">
              <div className="w-2 h-2 rounded-full bg-green-500 animate-pulse" />
              <div className="flex-1 text-sm">
                <span className="font-semibold text-navy">Kuryer xizmatidan:</span>{" "}
                <span className="text-warm-gray">
                  {data.liveStatus.statusComment ?? data.liveStatus.raw}
                </span>
              </div>
              <span className="text-xs text-warm-light whitespace-nowrap">
                {formatDateTime(data.liveStatus.lastUpdate)}
              </span>
            </div>
          )}
        </div>
      )}

      {/* Address */}
      <div className="card mb-6">
        <div className="flex items-start gap-3">
          <Home className="w-5 h-5 text-orange flex-shrink-0 mt-0.5" />
          <div className="flex-1">
            <p className="text-xs text-warm-light uppercase tracking-wider mb-1">
              Yetkazish manzili
            </p>
            <p className="text-navy">{data.deliveryAddress}</p>
          </div>
        </div>
      </div>

      {/* History timeline */}
      <div className="card">
        <h3 className="font-display font-bold text-xl mb-4">Tarix</h3>

        {data.history.length === 0 ? (
          <p className="text-warm-gray text-sm">Hali yangilanishlar yo&apos;q</p>
        ) : (
          <div className="space-y-4">
            {[...data.history].reverse().map((h, idx) => (
              <div key={idx} className="flex gap-4">
                <div className="flex flex-col items-center">
                  <div
                    className={`w-3 h-3 rounded-full ${
                      idx === 0 ? "bg-orange ring-4 ring-orange/20" : "bg-warm-light"
                    }`}
                  />
                  {idx < data.history.length - 1 && (
                    <div className="w-0.5 flex-1 bg-cream-deep my-1" />
                  )}
                </div>
                <div className="flex-1 pb-4">
                  <div className="flex items-center gap-2 mb-1 flex-wrap">
                    <span className="font-semibold text-navy text-sm">
                      {h.newStatus}
                    </span>
                    <span className="text-xs text-warm-light">
                      {formatDateTime(h.createdAt)}
                    </span>
                  </div>
                  {h.comment && (
                    <p className="text-sm text-warm-gray">{h.comment}</p>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Auto-refresh note */}
      <p className="text-xs text-warm-light text-center mt-6">
        🔄 Status har minutda avtomatik yangilanadi
      </p>
    </div>
  );
}

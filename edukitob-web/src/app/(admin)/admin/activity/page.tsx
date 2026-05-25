"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { adminApi } from "@/lib/api";
import { formatDateTime } from "@/lib/utils";
import {
  Activity,
  User,
  Package,
  BookOpen,
  ShieldCheck,
  Search,
  LogIn,
  UserPlus,
} from "lucide-react";

// Action → icon + color mapping
const ACTION_STYLE: Record<string, { icon: any; color: string; label: string }> = {
  UserLogin: { icon: LogIn, color: "bg-blue-100 text-blue-700", label: "Kirish" },
  UserRegistered: { icon: UserPlus, color: "bg-green-100 text-green-700", label: "Ro'yxat" },
  BookCreated: { icon: BookOpen, color: "bg-purple-100 text-purple-700", label: "Kitob qo'shildi" },
  BookUpdated: { icon: BookOpen, color: "bg-yellow-100 text-yellow-700", label: "Kitob tahrir" },
  BookDeleted: { icon: BookOpen, color: "bg-red-100 text-red-700", label: "Kitob o'chirildi" },
  OrderCreated: { icon: Package, color: "bg-orange-100 text-orange-700", label: "Buyurtma" },
  OrderStatusChanged: { icon: Package, color: "bg-indigo-100 text-indigo-700", label: "Holat" },
};

function styleFor(action: string) {
  return (
    ACTION_STYLE[action] ?? {
      icon: Activity,
      color: "bg-gray-100 text-gray-700",
      label: action,
    }
  );
}

export default function ActivityLogPage() {
  const [filters, setFilters] = useState({
    action: "",
    entityType: "",
    fromDate: "",
    toDate: "",
  });
  const [page, setPage] = useState(1);
  const [selectedId, setSelectedId] = useState<string | null>(null);

  const { data: stats } = useQuery({
    queryKey: ["audit", "stats"],
    queryFn: () => adminApi.auditStats(),
  });

  const { data: actions } = useQuery({
    queryKey: ["audit", "actions"],
    queryFn: () => adminApi.auditActions(),
  });

  const { data: entityTypes } = useQuery({
    queryKey: ["audit", "entity-types"],
    queryFn: () => adminApi.auditEntityTypes(),
  });

  const { data, isLoading } = useQuery({
    queryKey: ["audit", filters, page],
    queryFn: () =>
      adminApi.auditLogs({
        ...filters,
        page,
        pageSize: 50,
      }),
  });

  const { data: detail } = useQuery({
    queryKey: ["audit", "detail", selectedId],
    queryFn: () => adminApi.auditDetail(selectedId!),
    enabled: !!selectedId,
  });

  return (
    <div className="p-8">
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="font-display font-bold text-3xl text-navy">Activity Log</h1>
          <p className="text-warm-gray text-sm mt-1">
            Tizimdagi barcha amallar tarixi
          </p>
        </div>
        <div className="flex items-center gap-2 text-sm text-warm-gray">
          <ShieldCheck className="w-4 h-4" />
          Faqat ko&apos;rish (read-only)
        </div>
      </div>

      {/* Stats */}
      {stats && (
        <div className="grid grid-cols-3 gap-4 mb-6">
          <div className="bg-white rounded-2xl p-5 border border-[var(--border-subtle)]">
            <p className="text-xs text-warm-gray uppercase tracking-wider mb-1">Jami</p>
            <p className="font-display font-bold text-3xl">{stats.total}</p>
          </div>
          <div className="bg-white rounded-2xl p-5 border border-[var(--border-subtle)]">
            <p className="text-xs text-warm-gray uppercase tracking-wider mb-1">So&apos;nggi 24 soat</p>
            <p className="font-display font-bold text-3xl text-orange">{stats.last24h}</p>
          </div>
          <div className="bg-white rounded-2xl p-5 border border-[var(--border-subtle)]">
            <p className="text-xs text-warm-gray uppercase tracking-wider mb-1">So&apos;nggi 7 kun</p>
            <p className="font-display font-bold text-3xl text-navy">{stats.last7days}</p>
          </div>
        </div>
      )}

      {/* Filters */}
      <div className="bg-white rounded-2xl p-4 mb-4 border border-[var(--border-subtle)] grid sm:grid-cols-4 gap-3">
        <select
          value={filters.action}
          onChange={(e) => { setFilters({ ...filters, action: e.target.value }); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
        >
          <option value="">Barcha amallar</option>
          {actions?.map((a) => <option key={a} value={a}>{a}</option>)}
        </select>
        <select
          value={filters.entityType}
          onChange={(e) => { setFilters({ ...filters, entityType: e.target.value }); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
        >
          <option value="">Barcha obyektlar</option>
          {entityTypes?.map((t) => <option key={t} value={t}>{t}</option>)}
        </select>
        <input
          type="date"
          value={filters.fromDate}
          onChange={(e) => { setFilters({ ...filters, fromDate: e.target.value }); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
        />
        <input
          type="date"
          value={filters.toDate}
          onChange={(e) => { setFilters({ ...filters, toDate: e.target.value }); setPage(1); }}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
        />
      </div>

      <div className="grid lg:grid-cols-3 gap-4">
        {/* List */}
        <div className="lg:col-span-2 bg-white rounded-2xl border border-[var(--border-subtle)] overflow-hidden">
          {isLoading ? (
            <div className="p-10 text-center text-warm-gray">Yuklanmoqda...</div>
          ) : !data || data.items.length === 0 ? (
            <div className="p-10 text-center text-warm-gray">Yozuvlar yo&apos;q</div>
          ) : (
            <div className="divide-y divide-[var(--border-subtle)]">
              {data.items.map((log: any) => {
                const s = styleFor(log.action);
                const Icon = s.icon;
                return (
                  <button
                    key={log.id}
                    onClick={() => setSelectedId(log.id)}
                    className={`w-full text-left p-4 hover:bg-cream-soft transition-colors flex items-start gap-3 ${
                      selectedId === log.id ? "bg-orange-soft" : ""
                    }`}
                  >
                    <div className={`w-9 h-9 rounded-xl ${s.color} flex items-center justify-center flex-shrink-0`}>
                      <Icon className="w-4 h-4" />
                    </div>
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center justify-between gap-2 mb-1">
                        <span className="font-semibold text-sm">{s.label}</span>
                        <span className="text-xs text-warm-gray whitespace-nowrap">
                          {formatDateTime(log.createdAt)}
                        </span>
                      </div>
                      <p className="text-sm text-warm-gray line-clamp-2">{log.description}</p>
                      {log.userName && (
                        <div className="flex items-center gap-1 mt-1 text-xs text-warm-light">
                          <User className="w-3 h-3" />
                          {log.userName} · {log.userRole}
                        </div>
                      )}
                    </div>
                  </button>
                );
              })}
            </div>
          )}

          {data && data.totalPages > 1 && (
            <div className="flex items-center justify-between p-4 border-t border-[var(--border-subtle)]">
              <p className="text-sm text-warm-gray">
                Jami: <span className="font-semibold">{data.totalCount}</span>
              </p>
              <div className="flex gap-2">
                <button
                  disabled={page === 1}
                  onClick={() => setPage(page - 1)}
                  className="px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] disabled:opacity-40 text-sm"
                >
                  ←
                </button>
                <span className="text-sm self-center px-2">
                  {data.page} / {data.totalPages}
                </span>
                <button
                  disabled={page >= data.totalPages}
                  onClick={() => setPage(page + 1)}
                  className="px-3 py-1.5 rounded-lg border border-[var(--border-subtle)] disabled:opacity-40 text-sm"
                >
                  →
                </button>
              </div>
            </div>
          )}
        </div>

        {/* Detail panel */}
        <aside className="lg:sticky lg:top-4 h-fit">
          {!selectedId ? (
            <div className="bg-cream-deep rounded-2xl p-8 text-center text-warm-gray text-sm">
              Tafsilotni ko&apos;rish uchun chap tarafdan yozuvni tanlang
            </div>
          ) : !detail ? (
            <div className="bg-white rounded-2xl p-6 text-warm-gray text-sm">Yuklanmoqda...</div>
          ) : (
            <div className="bg-white rounded-2xl p-6 border border-[var(--border-subtle)] space-y-3 text-sm">
              <h3 className="font-display font-bold text-lg mb-3">Tafsilot</h3>
              <Row label="Action" value={detail.action} />
              <Row label="Obyekt" value={detail.entityType} />
              {detail.entityId && <Row label="Obyekt ID" value={detail.entityId} mono />}
              <Row label="Tavsif" value={detail.description} />
              <Row label="Foydalanuvchi" value={`${detail.userName ?? "—"} (${detail.userRole ?? "—"})`} />
              {detail.userPhone && <Row label="Telefon" value={detail.userPhone} />}
              {detail.ipAddress && <Row label="IP" value={detail.ipAddress} mono />}
              <Row label="Sana" value={formatDateTime(detail.createdAt)} />

              {detail.oldValue && (
                <div>
                  <p className="text-xs text-warm-light uppercase tracking-wider mb-1">Eski qiymat</p>
                  <pre className="bg-cream-soft rounded-lg p-2 text-xs overflow-x-auto whitespace-pre-wrap break-words">
                    {tryFormat(detail.oldValue)}
                  </pre>
                </div>
              )}
              {detail.newValue && (
                <div>
                  <p className="text-xs text-warm-light uppercase tracking-wider mb-1">Yangi qiymat</p>
                  <pre className="bg-cream-soft rounded-lg p-2 text-xs overflow-x-auto whitespace-pre-wrap break-words">
                    {tryFormat(detail.newValue)}
                  </pre>
                </div>
              )}
            </div>
          )}
        </aside>
      </div>
    </div>
  );
}

function Row({ label, value, mono = false }: { label: string; value: string; mono?: boolean }) {
  return (
    <div>
      <p className="text-xs text-warm-light uppercase tracking-wider mb-0.5">{label}</p>
      <p className={mono ? "font-mono text-xs" : "text-sm"}>{value || "—"}</p>
    </div>
  );
}

function tryFormat(json: string) {
  try {
    return JSON.stringify(JSON.parse(json), null, 2);
  } catch {
    return json;
  }
}

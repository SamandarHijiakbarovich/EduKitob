"use client";

import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { adminApi } from "@/lib/api";
import { Search } from "lucide-react";
import { toast } from "sonner";

export default function AdminUsersPage() {
  const qc = useQueryClient();
  const [search, setSearch] = useState("");
  const [role, setRole] = useState("");

  const { data, isLoading } = useQuery({
    queryKey: ["admin", "users", { search, role }],
    queryFn: () => adminApi.allUsers({ search, role, pageSize: 50 }),
  });

  const toggle = useMutation({
    mutationFn: (id: string) => adminApi.toggleUserActive(id),
    onSuccess: () => {
      toast.success("Yangilandi");
      qc.invalidateQueries({ queryKey: ["admin", "users"] });
    },
  });

  return (
    <div className="p-8">
      <h1 className="font-display font-bold text-3xl text-navy mb-6">Foydalanuvchilar</h1>

      <div className="bg-white rounded-2xl p-4 mb-4 border border-[var(--border)] flex gap-3">
        <div className="flex-1 relative">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 w-4 h-4 text-warm-light" />
          <input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="F.I.SH yoki telefon..."
            className="w-full pl-10 pr-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
          />
        </div>
        <select
          value={role}
          onChange={(e) => setRole(e.target.value)}
          className="px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none"
        >
          <option value="">Barcha rollar</option>
          <option value="Admin">Admin</option>
          <option value="Repetitor">Repetitor</option>
          <option value="Diller">Diller</option>
          <option value="Nashriyot">Nashriyot</option>
        </select>
      </div>

      <div className="bg-white rounded-2xl border border-[var(--border)] overflow-hidden">
        {isLoading ? (
          <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>
        ) : (
          <table className="w-full text-sm">
            <thead className="bg-cream-deep text-left text-xs uppercase tracking-wider text-warm-gray">
              <tr>
                <th className="px-4 py-3">F.I.SH</th>
                <th className="px-4 py-3">Telefon</th>
                <th className="px-4 py-3">Rol</th>
                <th className="px-4 py-3">Viloyat</th>
                <th className="px-4 py-3 text-center">Faol</th>
                <th className="px-4 py-3 text-right">Amal</th>
              </tr>
            </thead>
            <tbody>
              {data?.items?.map((u: any) => (
                <tr key={u.id} className="border-t border-[var(--border)]">
                  <td className="px-4 py-3 font-medium">{u.fullName}</td>
                  <td className="px-4 py-3 text-warm-gray">{u.phone}</td>
                  <td className="px-4 py-3">
                    <span className="bg-cream-deep px-2 py-1 rounded text-xs">{u.role}</span>
                  </td>
                  <td className="px-4 py-3 text-warm-gray">{u.regionName || "—"}</td>
                  <td className="px-4 py-3 text-center">
                    {u.isActive ? (
                      <span className="text-green-600 font-medium">✓</span>
                    ) : (
                      <span className="text-red-500 font-medium">✕</span>
                    )}
                  </td>
                  <td className="px-4 py-3 text-right">
                    <button
                      onClick={() => toggle.mutate(u.id)}
                      className="text-xs text-orange hover:underline"
                    >
                      {u.isActive ? "Bloklash" : "Faollashtirish"}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </div>
  );
}

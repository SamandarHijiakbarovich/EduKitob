"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { authApi, regionsApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { Loader2, User, GraduationCap } from "lucide-react";
import { toast } from "sonner";

type RoleOption = "Mijoz" | "Repetitor";

export default function RegisterPage() {
  const router = useRouter();
  const setUser = useAuthStore((s) => s.setUser);

  const [fullName, setFullName] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [regionId, setRegionId] = useState("");
  const [role, setRole] = useState<RoleOption>("Mijoz");
  const [loading, setLoading] = useState(false);

  const { data: regions } = useQuery({
    queryKey: ["regions"],
    queryFn: () => regionsApi.list(),
  });

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setLoading(true);
    try {
      const data = await authApi.register({
        fullName,
        phone,
        password,
        role,
        regionId: regionId || undefined,
      });
      setUser(data.user);
      toast.success(`Xush kelibsiz, ${data.user.fullName}!`);
      router.push("/");
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "Ro'yxat xatosi");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="min-h-[calc(100vh-200px)] flex items-center justify-center px-4 py-10">
      <div className="w-full max-w-md">
        <Link href="/" className="flex items-center justify-center mb-8">
          {/* eslint-disable-next-line @next/next/no-img-element */}
          <img src="/logo.svg" alt="EduKitob" className="h-20 w-auto" />
        </Link>

        <div className="bg-white rounded-3xl p-8 border border-[var(--border-subtle)]">
          <h1 className="font-display font-bold text-3xl text-navy mb-2">Ro&apos;yxatdan o&apos;tish</h1>
          <p className="text-sm text-warm-gray mb-6">Yangi hisob yarating</p>

          {/* Role selector */}
          <div className="mb-5">
            <label className="text-sm font-medium text-navy mb-2 block">Sizning maqsadingiz?</label>
            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => setRole("Mijoz")}
                className={`p-3 rounded-xl border-2 text-left transition-all ${
                  role === "Mijoz"
                    ? "border-orange bg-orange/5"
                    : "border-[var(--border-subtle)] hover:bg-cream-deep"
                }`}
              >
                <User className={`w-5 h-5 mb-1 ${role === "Mijoz" ? "text-orange" : "text-warm-gray"}`} />
                <div className="font-semibold text-sm">Mijoz</div>
                <div className="text-[11px] text-warm-gray">O&apos;quvchi / abituriyent</div>
              </button>
              <button
                type="button"
                onClick={() => setRole("Repetitor")}
                className={`p-3 rounded-xl border-2 text-left transition-all ${
                  role === "Repetitor"
                    ? "border-orange bg-orange/5"
                    : "border-[var(--border-subtle)] hover:bg-cream-deep"
                }`}
              >
                <GraduationCap className={`w-5 h-5 mb-1 ${role === "Repetitor" ? "text-orange" : "text-warm-gray"}`} />
                <div className="font-semibold text-sm">Repetitor</div>
                <div className="text-[11px] text-warm-gray">O&apos;qituvchi / ustoz</div>
              </button>
            </div>
            {role === "Repetitor" && (
              <p className="text-xs text-orange mt-2">
                💡 Repetitorlar uchun maxsus chegirma va ulgurji narxlar mavjud
              </p>
            )}
          </div>

          <form onSubmit={handleSubmit} className="space-y-4">
            <div>
              <label className="text-sm font-medium text-navy mb-1.5 block">F.I.SH</label>
              <input
                value={fullName}
                onChange={(e) => setFullName(e.target.value)}
                placeholder="Ali Valiyev"
                required
                className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>
            <div>
              <label className="text-sm font-medium text-navy mb-1.5 block">Telefon raqam</label>
              <input
                type="tel"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                placeholder="+998901234567"
                required
                className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>
            <div>
              <label className="text-sm font-medium text-navy mb-1.5 block">Parol</label>
              <input
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Kamida 6 belgi"
                required
                minLength={6}
                className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>
            <div>
              <label className="text-sm font-medium text-navy mb-1.5 block">Viloyat (ixtiyoriy)</label>
              <select
                value={regionId}
                onChange={(e) => setRegionId(e.target.value)}
                className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              >
                <option value="">Tanlanmagan</option>
                {regions?.map((r: any) => (
                  <option key={r.id} value={r.id}>{r.name}</option>
                ))}
              </select>
            </div>

            <button
              type="submit"
              disabled={loading}
              className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold transition-colors disabled:opacity-50"
            >
              {loading && <Loader2 className="w-4 h-4 animate-spin" />}
              Ro&apos;yxatdan o&apos;tish
            </button>
          </form>

          <p className="text-sm text-warm-gray text-center mt-6">
            Hisobingiz bormi?{" "}
            <Link href="/login" className="text-orange font-semibold hover:underline">
              Kirish
            </Link>
          </p>
        </div>
      </div>
    </div>
  );
}

"use client";

import { Suspense, useState } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { authApi } from "@/lib/api";
import { useAuthStore } from "@/store/auth";
import { BookOpen, Loader2 } from "lucide-react";
import { toast } from "sonner";

function LoginContent() {
  const router = useRouter();
  const params = useSearchParams();
  const setUser = useAuthStore((s) => s.setUser);

  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setLoading(true);
    try {
      const data = await authApi.login(phone, password);
      setUser(data.user);
      toast.success("Xush kelibsiz, " + data.user.fullName + "!");
      const from = params.get("from") || "/";
      router.push(from);
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "Login xatosi");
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

        <div className="bg-white rounded-3xl p-8 border border-[var(--border)]">
          <h1 className="font-display font-bold text-3xl text-navy mb-2">Kirish</h1>
          <p className="text-sm text-warm-gray mb-6">
            Hisobingizga kirib, buyurtma bering
          </p>

          <form onSubmit={handleSubmit} className="space-y-4">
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
                placeholder="••••••••"
                required
                minLength={6}
                className="w-full px-4 py-3 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>

            <button
              type="submit"
              disabled={loading}
              className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold transition-colors disabled:opacity-50"
            >
              {loading && <Loader2 className="w-4 h-4 animate-spin" />}
              Kirish
            </button>
          </form>

          <p className="text-sm text-warm-gray text-center mt-6">
            Hisobingiz yo&apos;qmi?{" "}
            <Link href="/register" className="text-orange font-semibold hover:underline">
              Ro&apos;yxatdan o&apos;ting
            </Link>
          </p>
        </div>

        <p className="text-xs text-warm-light text-center mt-6">
          Demo admin: <code>+998901234567</code> / <code>Admin@123456</code>
        </p>
      </div>
    </div>
  );
}

export default function LoginPage() {
  return (
    <Suspense>
      <LoginContent />
    </Suspense>
  );
}

"use client";

import { useEffect } from "react";
import { useRouter } from "next/navigation";
import { useAuthStore } from "@/store/auth";
import { User, Phone, Mail, MapPin, Shield, LogOut } from "lucide-react";
import Link from "next/link";

export default function ProfilePage() {
  const router = useRouter();
  const { user, isAuthenticated, isLoading, logout } = useAuthStore();

  useEffect(() => {
    if (!isLoading && !isAuthenticated) router.push("/login?from=/profile");
  }, [isAuthenticated, isLoading, router]);

  if (!user) return <div className="text-center py-20">Yuklanmoqda...</div>;

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8 py-10">
      <h1 className="font-display font-bold text-4xl text-navy mb-8">Profilim</h1>

      <div className="card mb-6">
        <div className="flex items-center gap-4 mb-6">
          <div className="w-20 h-20 rounded-2xl bg-orange flex items-center justify-center text-white text-2xl font-display font-bold">
            {user.fullName.charAt(0).toUpperCase()}
          </div>
          <div>
            <h2 className="font-display font-bold text-2xl">{user.fullName}</h2>
            <p className="text-sm text-warm-gray">{user.role}</p>
          </div>
        </div>

        <div className="grid sm:grid-cols-2 gap-4">
          <Field icon={Phone} label="Telefon" value={user.phone} />
          {user.email && <Field icon={Mail} label="Email" value={user.email} />}
          {user.regionName && <Field icon={MapPin} label="Viloyat" value={user.regionName} />}
          <Field icon={Shield} label="Holat" value={user.isActive ? "Faol" : "Bloklangan"} />
        </div>
      </div>

      <div className="grid sm:grid-cols-2 gap-4">
        <Link
          href="/orders"
          className="card hover:shadow-md transition-shadow flex items-center justify-between"
        >
          <div>
            <h3 className="font-display font-bold text-lg mb-1">📋 Buyurtmalarim</h3>
            <p className="text-sm text-warm-gray">Buyurtmalar tarixini ko&apos;rish</p>
          </div>
          <span className="text-2xl">→</span>
        </Link>

        <a
          href="https://t.me/EduKitob_uz_bot"
          target="_blank"
          className="card hover:shadow-md transition-shadow flex items-center justify-between"
        >
          <div>
            <h3 className="font-display font-bold text-lg mb-1">🤖 Telegram bot</h3>
            <p className="text-sm text-warm-gray">@EduKitob_uz_bot</p>
          </div>
          <span className="text-2xl">→</span>
        </a>
      </div>

      <button
        onClick={async () => {
          await logout();
          router.push("/");
        }}
        className="mt-6 inline-flex items-center gap-2 text-red-500 hover:underline"
      >
        <LogOut className="w-4 h-4" />
        Chiqish
      </button>
    </div>
  );
}

function Field({ icon: Icon, label, value }: { icon: any; label: string; value: string }) {
  return (
    <div className="flex items-center gap-3 p-3 bg-cream-soft rounded-xl">
      <Icon className="w-5 h-5 text-warm-gray" />
      <div>
        <p className="text-xs text-warm-light">{label}</p>
        <p className="text-sm font-medium">{value}</p>
      </div>
    </div>
  );
}

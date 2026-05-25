"use client";

import { useState, useRef } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { adminApi, categoriesApi, nashriyotlarApi } from "@/lib/api";
import { ArrowLeft, Upload, Loader2, BookOpen, X } from "lucide-react";
import { toast } from "sonner";

export default function NewBookPage() {
  const router = useRouter();
  const fileRef = useRef<HTMLInputElement>(null);
  const [uploading, setUploading] = useState(false);
  const [saving, setSaving] = useState(false);

  const [form, setForm] = useState({
    title: "",
    author: "",
    description: "",
    coverImageUrl: "",
    isbn: "",
    publishedYear: new Date().getFullYear(),
    pageCount: 0,
    price: 0,
    discountPrice: "",
    stockQuantity: 0,
    nashriyotId: "",
    categoryId: "",
  });

  const { data: categories } = useQuery({
    queryKey: ["categories"],
    queryFn: () => categoriesApi.list(),
  });
  const { data: nashriyotlar } = useQuery({
    queryKey: ["nashriyotlar"],
    queryFn: () => nashriyotlarApi.list(),
  });

  function update<K extends keyof typeof form>(key: K, value: any) {
    setForm((f) => ({ ...f, [key]: value }));
  }

  async function handleFileUpload(file: File) {
    setUploading(true);
    try {
      const { url } = await adminApi.uploadBookCover(file);
      update("coverImageUrl", url);
      toast.success("Rasm yuklandi");
    } catch (e: any) {
      toast.error("Yuklab bo'lmadi");
    } finally {
      setUploading(false);
    }
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!form.nashriyotId) return toast.error("Nashriyot tanlang");
    if (!form.categoryId) return toast.error("Kategoriya tanlang");
    if (form.price <= 0) return toast.error("Narx kiriting");

    setSaving(true);
    try {
      const payload = {
        ...form,
        discountPrice: form.discountPrice ? Number(form.discountPrice) : null,
        publishedYear: form.publishedYear || null,
        pageCount: form.pageCount || null,
      };
      const book = await adminApi.createBook(payload);
      toast.success("Kitob qo'shildi!");
      router.push("/admin/books");
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "Xato");
    } finally {
      setSaving(false);
    }
  }

  const apiBase = process.env.NEXT_PUBLIC_API_URL || "http://localhost:5191";
  const coverFullUrl = form.coverImageUrl
    ? (form.coverImageUrl.startsWith("http") ? form.coverImageUrl : apiBase + form.coverImageUrl)
    : "";

  return (
    <div className="p-8 max-w-5xl">
      <Link
        href="/admin/books"
        className="inline-flex items-center gap-2 text-sm text-warm-gray hover:text-orange mb-4"
      >
        <ArrowLeft className="w-4 h-4" /> Orqaga
      </Link>

      <h1 className="font-display font-bold text-3xl text-navy mb-6">
        Yangi kitob qo&apos;shish
      </h1>

      <form onSubmit={handleSubmit} className="grid lg:grid-cols-3 gap-6">
        {/* Cover */}
        <div className="lg:col-span-1">
          <div className="bg-white rounded-2xl p-4 border border-[var(--border)]">
            <label className="text-sm font-medium mb-3 block">Muqova rasm</label>
            <div className="aspect-[3/4] bg-cream-soft rounded-xl border-2 border-dashed border-[var(--border)] flex items-center justify-center overflow-hidden relative">
              {coverFullUrl ? (
                <>
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src={coverFullUrl} alt="Cover" className="w-full h-full object-cover" />
                  <button
                    type="button"
                    onClick={() => update("coverImageUrl", "")}
                    className="absolute top-2 right-2 bg-white p-1.5 rounded-full shadow"
                  >
                    <X className="w-4 h-4" />
                  </button>
                </>
              ) : (
                <BookOpen className="w-16 h-16 text-warm-light" />
              )}
            </div>
            <input
              ref={fileRef}
              type="file"
              accept="image/*"
              className="hidden"
              onChange={(e) => {
                const f = e.target.files?.[0];
                if (f) handleFileUpload(f);
              }}
            />
            <button
              type="button"
              onClick={() => fileRef.current?.click()}
              disabled={uploading}
              className="w-full mt-3 inline-flex items-center justify-center gap-2 bg-cream-deep hover:bg-cream-soft text-navy px-4 py-2.5 rounded-xl text-sm font-medium disabled:opacity-50"
            >
              {uploading ? <Loader2 className="w-4 h-4 animate-spin" /> : <Upload className="w-4 h-4" />}
              Rasm yuklash
            </button>
            <p className="text-xs text-warm-light mt-2 text-center">
              JPG/PNG · max 5MB
            </p>
          </div>
        </div>

        {/* Fields */}
        <div className="lg:col-span-2 space-y-4">
          <div className="bg-white rounded-2xl p-6 border border-[var(--border)] space-y-4">
            <div>
              <label className="text-sm font-medium mb-1.5 block">Kitob nomi *</label>
              <input
                value={form.title}
                onChange={(e) => update("title", e.target.value)}
                required
                className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>
            <div>
              <label className="text-sm font-medium mb-1.5 block">Muallif</label>
              <input
                value={form.author}
                onChange={(e) => update("author", e.target.value)}
                className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>
            <div>
              <label className="text-sm font-medium mb-1.5 block">Tavsifi</label>
              <textarea
                value={form.description}
                onChange={(e) => update("description", e.target.value)}
                rows={4}
                className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="text-sm font-medium mb-1.5 block">Nashriyot *</label>
                <select
                  value={form.nashriyotId}
                  onChange={(e) => update("nashriyotId", e.target.value)}
                  required
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                >
                  <option value="">Tanlang...</option>
                  {nashriyotlar?.map((n: any) => (
                    <option key={n.id} value={n.id}>{n.name}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">Kategoriya *</label>
                <select
                  value={form.categoryId}
                  onChange={(e) => update("categoryId", e.target.value)}
                  required
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                >
                  <option value="">Tanlang...</option>
                  {categories?.map((c) => (
                    <option key={c.id} value={c.id}>{c.name}</option>
                  ))}
                </select>
              </div>
            </div>

            <div className="grid grid-cols-3 gap-4">
              <div>
                <label className="text-sm font-medium mb-1.5 block">Narx (so&apos;m) *</label>
                <input
                  type="number"
                  value={form.price}
                  onChange={(e) => update("price", Number(e.target.value))}
                  required
                  min={0}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">Chegirma</label>
                <input
                  type="number"
                  value={form.discountPrice}
                  onChange={(e) => update("discountPrice", e.target.value)}
                  min={0}
                  placeholder="Ixtiyoriy"
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">Zaxira *</label>
                <input
                  type="number"
                  value={form.stockQuantity}
                  onChange={(e) => update("stockQuantity", Number(e.target.value))}
                  required
                  min={0}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
            </div>

            <div className="grid grid-cols-3 gap-4">
              <div>
                <label className="text-sm font-medium mb-1.5 block">Yili</label>
                <input
                  type="number"
                  value={form.publishedYear}
                  onChange={(e) => update("publishedYear", Number(e.target.value))}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">Sahifa</label>
                <input
                  type="number"
                  value={form.pageCount}
                  onChange={(e) => update("pageCount", Number(e.target.value))}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">ISBN</label>
                <input
                  value={form.isbn}
                  onChange={(e) => update("isbn", e.target.value)}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
            </div>
          </div>

          <button
            type="submit"
            disabled={saving}
            className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold disabled:opacity-50"
          >
            {saving && <Loader2 className="w-4 h-4 animate-spin" />}
            Kitobni qo&apos;shish
          </button>
        </div>
      </form>
    </div>
  );
}

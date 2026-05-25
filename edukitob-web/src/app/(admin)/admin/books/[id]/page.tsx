"use client";

import { use, useState, useRef, useEffect } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { adminApi, booksApi, categoriesApi, nashriyotlarApi } from "@/lib/api";
import { imageUrl } from "@/lib/imageUrl";
import { ArrowLeft, Upload, Loader2, BookOpen, X, Save, Trash2 } from "lucide-react";
import { toast } from "sonner";

export default function EditBookPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params);
  const router = useRouter();
  const fileRef = useRef<HTMLInputElement>(null);
  const [uploading, setUploading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);

  const [form, setForm] = useState({
    title: "",
    author: "",
    description: "",
    coverImageUrl: "",
    isbn: "",
    publishedYear: 0,
    pageCount: 0,
    price: 0,
    discountPrice: "",
    stockQuantity: 0,
    categoryId: "",
    isAvailable: true,
    isFeatured: false,
  });

  const { data: book, isLoading } = useQuery({
    queryKey: ["book", id],
    queryFn: () => booksApi.getById(id),
  });

  const { data: categories } = useQuery({
    queryKey: ["categories"],
    queryFn: () => categoriesApi.list(),
  });

  // Forma to'ldirish
  useEffect(() => {
    if (book) {
      setForm({
        title: book.title || "",
        author: book.author || "",
        description: book.description || "",
        coverImageUrl: book.coverImageUrl || "",
        isbn: book.isbn || "",
        publishedYear: book.publishedYear || 0,
        pageCount: book.pageCount || 0,
        price: book.price || 0,
        discountPrice: book.discountPrice?.toString() || "",
        stockQuantity: book.stockQuantity || 0,
        categoryId: book.categoryId || "",
        isAvailable: book.isAvailable,
        isFeatured: book.isFeatured,
      });
    }
  }, [book]);

  function update<K extends keyof typeof form>(key: K, value: any) {
    setForm((f) => ({ ...f, [key]: value }));
  }

  async function handleFileUpload(file: File) {
    setUploading(true);
    try {
      const { url } = await adminApi.uploadBookCover(file);
      update("coverImageUrl", url);
      toast.success("Rasm yuklandi");
    } catch {
      toast.error("Yuklab bo'lmadi");
    } finally {
      setUploading(false);
    }
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      const payload = {
        ...form,
        discountPrice: form.discountPrice ? Number(form.discountPrice) : null,
        publishedYear: form.publishedYear || null,
        pageCount: form.pageCount || null,
      };
      await adminApi.updateBook(id, payload);
      toast.success("Saqlandi!");
      router.push("/admin/books");
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "Xato");
    } finally {
      setSaving(false);
    }
  }

  async function handleDelete() {
    if (!confirm(`'${book?.title}' o'chirilsinmi?`)) return;
    setDeleting(true);
    try {
      await adminApi.deleteBook(id);
      toast.success("O'chirildi");
      router.push("/admin/books");
    } catch {
      toast.error("Xato");
    } finally {
      setDeleting(false);
    }
  }

  if (isLoading) {
    return <div className="text-center py-20 text-warm-gray">Yuklanmoqda...</div>;
  }
  if (!book) {
    return <div className="text-center py-20 text-red-500">Kitob topilmadi</div>;
  }

  return (
    <div className="p-8 max-w-5xl">
      <div className="flex items-center justify-between mb-4">
        <Link
          href="/admin/books"
          className="inline-flex items-center gap-2 text-sm text-warm-gray hover:text-orange"
        >
          <ArrowLeft className="w-4 h-4" /> Orqaga
        </Link>
        <button
          onClick={handleDelete}
          disabled={deleting}
          className="inline-flex items-center gap-2 text-sm text-red-500 hover:underline disabled:opacity-50"
        >
          {deleting ? <Loader2 className="w-4 h-4 animate-spin" /> : <Trash2 className="w-4 h-4" />}
          O&apos;chirish
        </button>
      </div>

      <h1 className="font-display font-bold text-3xl text-navy mb-1">
        Kitobni tahrirlash
      </h1>
      <p className="text-warm-gray mb-6 text-sm">{book.title}</p>

      <form onSubmit={handleSubmit} className="grid lg:grid-cols-3 gap-6">
        {/* Cover */}
        <div className="lg:col-span-1">
          <div className="bg-white rounded-2xl p-4 border border-[var(--border-subtle)]">
            <label className="text-sm font-medium mb-3 block">Muqova rasm</label>
            <div className="aspect-[3/4] bg-cream-deep rounded-xl border-2 border-dashed border-[var(--border-subtle)] flex items-center justify-center overflow-hidden relative">
              {form.coverImageUrl ? (
                <>
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src={imageUrl(form.coverImageUrl)} alt="" className="w-full h-full object-cover" />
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
              Rasm almashtirish
            </button>
          </div>

          {/* Flags */}
          <div className="bg-white rounded-2xl p-4 border border-[var(--border-subtle)] mt-4 space-y-3">
            <label className="flex items-center gap-3 cursor-pointer">
              <input
                type="checkbox"
                checked={form.isAvailable}
                onChange={(e) => update("isAvailable", e.target.checked)}
                className="w-4 h-4 accent-orange"
              />
              <span className="text-sm font-medium">Mavjud (sotuvda)</span>
            </label>
            <label className="flex items-center gap-3 cursor-pointer">
              <input
                type="checkbox"
                checked={form.isFeatured}
                onChange={(e) => update("isFeatured", e.target.checked)}
                className="w-4 h-4 accent-orange"
              />
              <span className="text-sm font-medium">⭐ Tanlangan (featured)</span>
            </label>
          </div>
        </div>

        {/* Fields */}
        <div className="lg:col-span-2 space-y-4">
          <div className="bg-white rounded-2xl p-6 border border-[var(--border-subtle)] space-y-4">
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

            <div>
              <label className="text-sm font-medium mb-1.5 block">Kategoriya</label>
              <select
                value={form.categoryId}
                onChange={(e) => update("categoryId", e.target.value)}
                className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
              >
                {categories?.map((c) => (
                  <option key={c.id} value={c.id}>{c.name}</option>
                ))}
              </select>
            </div>

            <div className="grid grid-cols-3 gap-4">
              <div>
                <label className="text-sm font-medium mb-1.5 block">Narx (so&apos;m)</label>
                <input
                  type="number"
                  value={form.price}
                  onChange={(e) => update("price", Number(e.target.value))}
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
                <label className="text-sm font-medium mb-1.5 block">Zaxira</label>
                <input
                  type="number"
                  value={form.stockQuantity}
                  onChange={(e) => update("stockQuantity", Number(e.target.value))}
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
                  value={form.publishedYear || ""}
                  onChange={(e) => update("publishedYear", Number(e.target.value))}
                  className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm outline-none focus:ring-2 focus:ring-orange/30"
                />
              </div>
              <div>
                <label className="text-sm font-medium mb-1.5 block">Sahifa</label>
                <input
                  type="number"
                  value={form.pageCount || ""}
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

          <div className="flex gap-3">
            <Link
              href="/admin/books"
              className="flex-1 inline-flex items-center justify-center gap-2 bg-white border border-[var(--border-subtle)] text-navy px-6 py-3.5 rounded-2xl font-semibold hover:bg-cream-deep"
            >
              Bekor qilish
            </Link>
            <button
              type="submit"
              disabled={saving}
              className="flex-[2] inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-6 py-3.5 rounded-2xl font-semibold disabled:opacity-50"
            >
              {saving ? <Loader2 className="w-4 h-4 animate-spin" /> : <Save className="w-4 h-4" />}
              Saqlash
            </button>
          </div>
        </div>
      </form>
    </div>
  );
}

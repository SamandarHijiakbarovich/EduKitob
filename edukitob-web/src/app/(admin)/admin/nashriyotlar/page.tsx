"use client";

import { useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { adminApi, nashriyotlarApi } from "@/lib/api";
import { Plus, Loader2, X } from "lucide-react";
import { toast } from "sonner";

export default function AdminNashriyotlarPage() {
  const qc = useQueryClient();
  const [open, setOpen] = useState(false);

  const { data: list, isLoading } = useQuery({
    queryKey: ["admin", "nashriyotlar"],
    queryFn: () => nashriyotlarApi.list(),
  });

  return (
    <div className="p-8">
      <div className="flex items-center justify-between mb-6">
        <h1 className="font-display font-bold text-3xl text-navy">Nashriyotlar</h1>
        <button
          onClick={() => setOpen(true)}
          className="inline-flex items-center gap-2 bg-orange hover:bg-orange-dark text-white px-4 py-2.5 rounded-xl text-sm font-semibold"
        >
          <Plus className="w-4 h-4" /> Yangi nashriyot
        </button>
      </div>

      <div className="grid sm:grid-cols-2 lg:grid-cols-3 gap-4">
        {isLoading ? (
          <p className="text-warm-gray">Yuklanmoqda...</p>
        ) : (
          list?.map((n: any) => (
            <div key={n.id} className="bg-white rounded-2xl p-5 border border-[var(--border)]">
              <h3 className="font-display font-bold text-lg mb-1">{n.name}</h3>
              <p className="text-sm text-warm-gray mb-3 line-clamp-2">{n.description}</p>
              <div className="text-xs text-warm-light">
                📚 {n.booksCount} ta kitob
              </div>
            </div>
          ))
        )}
      </div>

      {open && (
        <NewNashriyotModal
          onClose={() => setOpen(false)}
          onSuccess={() => {
            setOpen(false);
            qc.invalidateQueries({ queryKey: ["admin", "nashriyotlar"] });
          }}
        />
      )}
    </div>
  );
}

function NewNashriyotModal({ onClose, onSuccess }: { onClose: () => void; onSuccess: () => void }) {
  const [form, setForm] = useState({
    name: "",
    phone: "",
    email: "",
    tempPassword: "Nashriyot@2025",
    website: "",
    description: "",
    address: "",
  });
  const [saving, setSaving] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      await adminApi.createNashriyot(form);
      toast.success("Qo'shildi!");
      onSuccess();
    } catch (e: any) {
      toast.error(e?.response?.data?.error || "Xato");
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center p-4 z-50">
      <div className="bg-white rounded-2xl p-6 w-full max-w-lg">
        <div className="flex items-center justify-between mb-4">
          <h2 className="font-display font-bold text-xl">Yangi nashriyot</h2>
          <button onClick={onClose}><X className="w-5 h-5" /></button>
        </div>
        <form onSubmit={handleSubmit} className="space-y-3">
          <input required placeholder="Nomi *" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <input required placeholder="Telefon *" value={form.phone} onChange={(e) => setForm({ ...form, phone: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <input type="email" placeholder="Email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <input required placeholder="Vaqtinchalik parol *" value={form.tempPassword} onChange={(e) => setForm({ ...form, tempPassword: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <input placeholder="Veb-sayt" value={form.website} onChange={(e) => setForm({ ...form, website: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <input placeholder="Manzil" value={form.address} onChange={(e) => setForm({ ...form, address: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />
          <textarea placeholder="Tavsifi" rows={3} value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} className="w-full px-4 py-2.5 bg-cream-soft rounded-xl text-sm" />

          <button
            type="submit"
            disabled={saving}
            className="w-full inline-flex items-center justify-center gap-2 bg-orange hover:bg-orange-dark text-white px-4 py-3 rounded-xl text-sm font-semibold disabled:opacity-50"
          >
            {saving && <Loader2 className="w-4 h-4 animate-spin" />}
            Saqlash
          </button>
        </form>
      </div>
    </div>
  );
}

"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Phone, Mail, MapPin } from "lucide-react";
import { useT } from "@/store/i18n";

export function Footer() {
  const pathname = usePathname();
  const t = useT();
  if (pathname?.startsWith("/admin")) return null;
  return (
    <footer className="bg-navy text-cream mt-20">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-12">
        <div className="grid md:grid-cols-4 gap-8">
          <div>
            <Link href="/" className="flex items-center gap-3 mb-4">
              {/* eslint-disable-next-line @next/next/no-img-element */}
              <img src="/logo-mark.svg" alt="" className="h-14 w-auto" />
              <span className="font-[family-name:var(--font-montserrat)] font-extrabold text-3xl tracking-tight">
                <span className="text-cream">Edu</span><span className="text-orange">Kitob</span>
              </span>
            </Link>
            <p className="text-sm text-warm-light">{t("footer.about")}</p>
          </div>

          <div>
            <h4 className="font-display font-bold mb-4">{t("footer.quickLinks")}</h4>
            <ul className="space-y-2 text-sm text-warm-light">
              <li><Link href="/catalog" className="hover:text-orange">{t("nav.books")}</Link></li>
              <li><Link href="/catalog?featured=true" className="hover:text-orange">{t("nav.featured")}</Link></li>
              <li><Link href="/orders" className="hover:text-orange">{t("nav.orders")}</Link></li>
            </ul>
          </div>

          <div>
            <h4 className="font-display font-bold mb-4">{t("footer.contact")}</h4>
            <ul className="space-y-2 text-sm text-warm-light">
              <li>
                <a href="tel:+998937650083" className="flex items-center gap-2 hover:text-orange">
                  <Phone className="w-4 h-4" /> +998 93 765 00 83
                </a>
              </li>
              <li>
                <a href="mailto:info@edukitob.uz" className="flex items-center gap-2 hover:text-orange">
                  <Mail className="w-4 h-4" /> info@edukitob.uz
                </a>
              </li>
              <li className="flex items-center gap-2"><MapPin className="w-4 h-4" /> Toshkent, O&apos;zbekiston</li>
            </ul>
          </div>

          <div>
            <h4 className="font-display font-bold mb-4">{t("footer.telegramBot")}</h4>
            <p className="text-sm text-warm-light mb-3">{t("footer.botDesc")}</p>
            <a
              href="https://t.me/EduKitob_uz_bot"
              target="_blank"
              className="inline-block bg-orange text-white px-4 py-2 rounded-xl text-sm font-semibold hover:bg-orange-dark transition-colors"
            >
              @EduKitob_uz_bot
            </a>
          </div>
        </div>

        <div className="border-t border-warm-gray/20 mt-10 pt-6 text-center text-sm text-warm-light">
          © {new Date().getFullYear()} EduKitob. {t("footer.rights")}
        </div>
      </div>
    </footer>
  );
}

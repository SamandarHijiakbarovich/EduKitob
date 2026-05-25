# 📚 EduKitob Platform — Backend API

> O'zbekistondagi ta'lim kitoblari agregatori platformasi uchun ishlab chiqilgan **ASP.NET Core 9** backend.

[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)](https://dotnet.microsoft.com/)
[![Docker](https://img.shields.io/badge/Docker-Ready-2496ED)](https://www.docker.com/)
[![License](https://img.shields.io/badge/license-Proprietary-blue)]()

---

## 📋 Loyiha haqida

EduKitob — repetitor o'qituvchilar uchun barcha yirik nashriyotlarning DTM, Milliy Sertifikat va umumta'lim kitoblarini bir joydan buyurtma berish imkonini beruvchi platforma. **Dropshipping model**: nashriyot omboridan to'g'ridan-to'g'ri repetitorga yetkaziladi.

## 🏗 Arxitektura (Clean Architecture)

```
EduKitob/
├── src/
│   ├── EduKitob.Domain/         → Entities, Enums, Common
│   ├── EduKitob.Application/    → DTOs, Service Interfaces
│   ├── EduKitob.Infrastructure/ → EF Core, Services, Repos
│   └── EduKitob.Api/            → Controllers, Program.cs
├── Dockerfile
├── docker-compose.yml
└── deploy.ps1
```

## 🛠 Texnologiyalar

- **ASP.NET Core 9** — Web API
- **Entity Framework Core 9** — SQL Server
- **JWT Bearer** — Authentication
- **Telegram.Bot 22.4** — Bot integratsiyasi
- **ClosedXML** — Excel hisobotlar
- **BCrypt.Net** — Parol hash
- **Eskiz.uz** — SMS / OTP
- **Click & Payme** — To'lov (placeholder)
- **Swagger UI** — API hujjatlash

## 👥 Foydalanuvchi rollari

| Rol | Vazifa |
|-----|--------|
| **Admin** | Tizimni boshqarish, hisobotlar |
| **Repetitor** | Kitob buyurtma berish |
| **Diller** | Viloyat buyurtmalarini boshqarish |
| **Nashriyot** | Kitoblarini qo'shish va boshqarish |

## 📡 API Endpointlar (90+)

### 🔐 Auth & OTP
```
POST /api/auth/login            — Kirish
POST /api/auth/register         — Ro'yxat
POST /api/auth/refresh          — Token yangilash
POST /api/auth/change-password  — Parol o'zgartirish
POST /api/auth/logout           — Chiqish
POST /api/otp/send              — SMS OTP yuborish (Eskiz.uz)
POST /api/otp/verify            — OTP tekshirish
```

### 📚 Books
```
GET    /api/books                    — Ro'yxat (filter, sort, pagination)
GET    /api/books/featured           — Tanlangan
GET    /api/books/search?q=...       — Qidirish
GET    /api/books/{id}               — Bitta kitob
GET    /api/books/slug/{slug}        — Slug bo'yicha
GET    /api/books/by-nashriyot/{id}  — Nashriyot kitoblari
POST   /api/books        [Admin/Nashriyot]
PUT    /api/books/{id}   [Admin/Nashriyot]
DELETE /api/books/{id}   [Admin]
```

### 🛒 Cart
```
GET    /api/cart           — Savatni ko'rish
POST   /api/cart/add       — Qo'shish
DELETE /api/cart/item/{id} — O'chirish
DELETE /api/cart/clear     — Tozalash
```

### 📦 Orders
```
POST /api/orders                       — Yaratish
GET  /api/orders/my                    — Mening buyurtmalarim
GET  /api/orders/{id}                  — Bitta buyurtma
GET  /api/orders/number/{number}       — Raqami bo'yicha
POST /api/orders/{id}/cancel           — Bekor qilish
GET  /api/orders            [Admin/Diller]
PUT  /api/orders/{id}/status [Admin/Diller]
```

### 🏢 Categories, Regions, Nashriyotlar, Dillerlar, Users
To'liq CRUD endpointlar (Swagger'da ko'ring)

### 📊 Dashboard [Admin]
```
GET /api/dashboard/stats             — Umumiy statistika
GET /api/dashboard/revenue-chart     — Oylik daromad
GET /api/dashboard/top-books         — TOP kitoblar
GET /api/dashboard/orders-by-region  — Viloyat bo'yicha
GET /api/dashboard/top-repetitorlar  — Eng faollar
```

### 📈 Reports [Admin/Diller] — Excel
```
GET /api/reports/orders/excel        — Buyurtmalar
GET /api/reports/books/stock-excel   — Zaxira
GET /api/reports/users/excel         — Foydalanuvchilar
```

### 💳 Payments
```
POST /api/payments/click/webhook   — Click webhook
POST /api/payments/payme/webhook   — Payme webhook
POST /api/payments/create-link     — To'lov URL yaratish
```

### 🤖 Telegram & Boshqalar
```
POST /api/telegram/webhook/{secret}  — Telegram update handler
GET  /api/notifications              — Bildirishnomalar
POST /api/files/upload/book-cover    — Rasm yuklash
GET  /api/health                     — Servis holati
```

## 🚀 Ishga tushirish

### Variant A: Docker (tavsiya etiladi)

```powershell
# 1. Image qurish
.\deploy.ps1 -Build

# 2. Ishga tushirish (SQL Server + API)
.\deploy.ps1 -Start

# 3. Loglarni kuzatish
.\deploy.ps1 -Logs

# Swagger: http://localhost:8080/swagger
```

### Variant B: Local development

```powershell
# SQL Server (LocalDB yoki Express) ishga tushgan bo'lishi kerak
# appsettings.Development.json — connection string sozlash

cd src/EduKitob.Api
dotnet run
# https://localhost:7XXX/swagger
```

## 🤖 Telegram Bot

Bot token: ✅ **sozlangan** (`appsettings.json`)

**Bot komandalari:**
- `/start` — Telefon raqami orqali ro'yxatdan o'tish
- 📚 Kitoblar — Kategoriyalar
- 📋 Buyurtmalarim — Tarix
- 🛒 Savat
- ❓ Yordam

**Webhook o'rnatish (deploy qilingach):**

```powershell
.\deploy.ps1 -SetWebhook
# So'ngra server URL kiritasiz
```

Yoki qo'lda:
```
https://api.telegram.org/bot{TOKEN}/setWebhook?url=https://server.uz/api/telegram/webhook/{SECRET}
```

## 🔑 Default Admin

- **Phone:** `+998901234567`
- **Password:** `Admin@123456`

> ⚠️ Produksiyada o'zgartiring!

## 📊 Boshlang'ich ma'lumotlar

Birinchi ishga tushganda avtomatik seed:

- ✅ 12 viloyat + Toshkent shahri + Qoraqalpog'iston (14 hudud)
- ✅ 12 ta kategoriya (DTM, Milliy Sertifikat, fanlar)
- ✅ Admin foydalanuvchi
- ✅ 2 nashriyot (Lider Books, Sharq)
- ✅ 6 ta namuna kitob

## 🔧 Sozlamalar (appsettings.json)

| Bo'lim | Maydon | Tavsif |
|--------|--------|--------|
| ConnectionStrings | DefaultConnection | SQL Server |
| Jwt | Secret | 32+ belgi, kuchli |
| Telegram | BotToken | @BotFather'dan |
| Sms.Eskiz | Email, Password | https://eskiz.uz |
| Payments.Click | ServiceId, MerchantId, SecretKey | https://click.uz |
| Payments.Payme | MerchantId, SecretKey | https://payme.uz |

## 🐳 Docker komandalar

```powershell
.\deploy.ps1 -Build    # Build image
.\deploy.ps1 -Start    # Start (API + DB)
.\deploy.ps1 -Stop     # Stop
.\deploy.ps1 -Restart  # Restart API
.\deploy.ps1 -Logs     # Follow logs
.\deploy.ps1 -Status   # Container status
.\deploy.ps1 -Clean    # Delete all + volumes
```

## 📞 Yordam

- 🌐 **Website:** edukitob.uz
- 📧 **Email:** info@edukitob.uz
- 💬 **Telegram:** @edukitob_support

---

**EduKitob © 2025** — O'zbekiston ta'lim kitoblari aggregatori

using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Regions.AnyAsync()) return;

        var regions = new List<Region>
        {
            new() { Name = "Toshkent shahri", NameUz = "Toshkent shahri", Code = "TSH" },
            new() { Name = "Toshkent viloyati", NameUz = "Toshkent viloyati", Code = "TV" },
            new() { Name = "Andijon", NameUz = "Andijon viloyati", Code = "AND" },
            new() { Name = "Farg'ona", NameUz = "Farg'ona viloyati", Code = "FAR" },
            new() { Name = "Namangan", NameUz = "Namangan viloyati", Code = "NAM" },
            new() { Name = "Samarqand", NameUz = "Samarqand viloyati", Code = "SAM" },
            new() { Name = "Buxoro", NameUz = "Buxoro viloyati", Code = "BUX" },
            new() { Name = "Qashqadaryo", NameUz = "Qashqadaryo viloyati", Code = "QAS" },
            new() { Name = "Surxondaryo", NameUz = "Surxondaryo viloyati", Code = "SUR" },
            new() { Name = "Xorazm", NameUz = "Xorazm viloyati", Code = "XOR" },
            new() { Name = "Navoiy", NameUz = "Navoiy viloyati", Code = "NAV" },
            new() { Name = "Jizzax", NameUz = "Jizzax viloyati", Code = "JIZ" },
            new() { Name = "Sirdaryo", NameUz = "Sirdaryo viloyati", Code = "SIR" },
            new() { Name = "Qoraqalpog'iston", NameUz = "Qoraqalpog'iston Respublikasi", Code = "QQR" },
        };
        context.Regions.AddRange(regions);

        var categories = new List<Category>
        {
            new() { Name = "DTM Tayyorlov", Slug = "dtm-tayyorlov", SortOrder = 1 },
            new() { Name = "Milliy Sertifikat", Slug = "milliy-sertifikat", SortOrder = 2 },
            new() { Name = "Matematika", Slug = "matematika", SortOrder = 3 },
            new() { Name = "Fizika", Slug = "fizika", SortOrder = 4 },
            new() { Name = "Kimyo", Slug = "kimyo", SortOrder = 5 },
            new() { Name = "Biologiya", Slug = "biologiya", SortOrder = 6 },
            new() { Name = "Ingliz tili", Slug = "ingliz-tili", SortOrder = 7 },
            new() { Name = "Tarix", Slug = "tarix", SortOrder = 8 },
            new() { Name = "Ona tili va adabiyot", Slug = "ona-tili", SortOrder = 9 },
            new() { Name = "Geografiya", Slug = "geografiya", SortOrder = 10 },
            new() { Name = "Maktab darsliklari", Slug = "maktab-darsliklari", SortOrder = 11 },
            new() { Name = "Boshqa kitoblar", Slug = "boshqa-kitoblar", SortOrder = 12 },
        };
        context.Categories.AddRange(categories);

        await context.SaveChangesAsync();

        // Admin user
        if (!await context.Users.AnyAsync(u => u.Role == UserRole.Admin))
        {
            var admin = new User
            {
                FullName = "EduKitob Admin",
                Phone = "+998901234567",
                Email = "admin@edukitob.uz",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123456"),
                Role = UserRole.Admin,
                IsActive = true,
                IsVerified = true,
            };
            context.Users.Add(admin);
            await context.SaveChangesAsync();
        }

        await SeedSampleNashriyotlarAndBooksAsync(context);
    }

    private static async Task SeedSampleNashriyotlarAndBooksAsync(AppDbContext context)
    {
        if (await context.Nashriyotlar.AnyAsync()) return;

        // Lider Books
        var lider = new User
        {
            FullName = "Lider Books",
            Phone = "+998712345678",
            Email = "info@liderbooks.uz",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("LiderBooks@2025"),
            Role = UserRole.Nashriyot,
            IsActive = true,
            IsVerified = true,
        };
        var liderNashriyot = new Nashriyot
        {
            UserId = lider.Id,
            Name = "Lider Books",
            Description = "DTM va Milliy Sertifikatga tayyorlov bo'yicha yetakchi nashriyot",
            Website = "https://liderbooks.uz",
            ContactPhone = "+998712345678",
            ContactEmail = "info@liderbooks.uz",
            Address = "Toshkent shahri, Yunusobod tumani",
            IsActive = true,
            IsVerified = true,
        };

        var sharq = new User
        {
            FullName = "Sharq Nashriyoti",
            Phone = "+998712345679",
            Email = "info@sharq.uz",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Sharq@2025"),
            Role = UserRole.Nashriyot,
            IsActive = true,
            IsVerified = true,
        };
        var sharqNashriyot = new Nashriyot
        {
            UserId = sharq.Id,
            Name = "Sharq",
            Description = "O'zbekiston bolalar va o'quvchilar uchun kitoblar",
            Website = "https://sharq.uz",
            ContactPhone = "+998712345679",
            IsActive = true,
            IsVerified = true,
        };

        context.Users.AddRange(lider, sharq);
        context.Nashriyotlar.AddRange(liderNashriyot, sharqNashriyot);
        await context.SaveChangesAsync();

        // Kategoriyalarni olamiz
        var dtmCat = await context.Categories.FirstAsync(c => c.Slug == "dtm-tayyorlov");
        var mathCat = await context.Categories.FirstAsync(c => c.Slug == "matematika");
        var physCat = await context.Categories.FirstAsync(c => c.Slug == "fizika");
        var engCat = await context.Categories.FirstAsync(c => c.Slug == "ingliz-tili");
        var msCat = await context.Categories.FirstAsync(c => c.Slug == "milliy-sertifikat");

        var sampleBooks = new List<Book>
        {
            new() {
                Title = "DTM Matematika to'plami 2025",
                Author = "Lider Books jamoasi",
                Description = "DTM imtihoniga tayyorlov uchun to'liq matematika kitobi. Test va misollar bilan.",
                Price = 45000m, DiscountPrice = 35000m,
                StockQuantity = 250, IsAvailable = true, IsFeatured = true,
                NashriyotId = liderNashriyot.Id, CategoryId = mathCat.Id,
                Slug = "dtm-matematika-toplami-2025",
                PublishedYear = 2025, PageCount = 320, ISBN = "978-9943-01-0001-1",
                Rating = 4.8, ReviewCount = 156,
            },
            new() {
                Title = "Fizika - DTM Tayyorlov",
                Author = "Olimov A.A.",
                Description = "Fizika fanidan DTM testlariga to'liq tayyorlanish uchun qo'llanma.",
                Price = 40000m, DiscountPrice = 32000m,
                StockQuantity = 180, IsAvailable = true, IsFeatured = true,
                NashriyotId = liderNashriyot.Id, CategoryId = physCat.Id,
                Slug = "fizika-dtm-tayyorlov",
                PublishedYear = 2025, PageCount = 280, ISBN = "978-9943-01-0002-8",
                Rating = 4.6, ReviewCount = 89,
            },
            new() {
                Title = "Ingliz tili B2 - Milliy Sertifikat",
                Author = "Karimova D.S.",
                Description = "Milliy Sertifikat B2 darajasi uchun to'liq tayyorgarlik kitobi.",
                Price = 50000m,
                StockQuantity = 200, IsAvailable = true, IsFeatured = true,
                NashriyotId = liderNashriyot.Id, CategoryId = engCat.Id,
                Slug = "ingliz-tili-b2-milliy-sertifikat",
                PublishedYear = 2024, PageCount = 350, ISBN = "978-9943-01-0003-5",
                Rating = 4.9, ReviewCount = 230,
            },
            new() {
                Title = "Algebra 10-11 sinf",
                Author = "Mirzakulov U.",
                Description = "Maktab dasturiga muvofiq algebra kitobi.",
                Price = 28000m,
                StockQuantity = 120, IsAvailable = true,
                NashriyotId = sharqNashriyot.Id, CategoryId = mathCat.Id,
                Slug = "algebra-10-11-sinf",
                PublishedYear = 2024, PageCount = 240, ISBN = "978-9943-02-0001-2",
                Rating = 4.3, ReviewCount = 42,
            },
            new() {
                Title = "Milliy Sertifikat Geometriya",
                Author = "Yusupov B.",
                Description = "Milliy Sertifikatga tayyorlov uchun geometriya bo'limi.",
                Price = 38000m, DiscountPrice = 30000m,
                StockQuantity = 95, IsAvailable = true,
                NashriyotId = liderNashriyot.Id, CategoryId = msCat.Id,
                Slug = "milliy-sertifikat-geometriya",
                PublishedYear = 2025, PageCount = 210, ISBN = "978-9943-01-0004-2",
                Rating = 4.5, ReviewCount = 67,
            },
            new() {
                Title = "DTM Test Banki — Universal",
                Author = "Lider Books jamoasi",
                Description = "Barcha fanlardan DTM test namunalari.",
                Price = 55000m, DiscountPrice = 42000m,
                StockQuantity = 300, IsAvailable = true, IsFeatured = true,
                NashriyotId = liderNashriyot.Id, CategoryId = dtmCat.Id,
                Slug = "dtm-test-banki-universal",
                PublishedYear = 2025, PageCount = 480, ISBN = "978-9943-01-0005-9",
                Rating = 4.7, ReviewCount = 312,
            },
        };

        context.Books.AddRange(sampleBooks);
        await context.SaveChangesAsync();
    }
}

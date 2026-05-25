using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using DomainUser = EduKitob.Domain.Entities.User;
using TgUser = Telegram.Bot.Types.User;

namespace EduKitob.Infrastructure.Services;

public class TelegramBotService(
    IConfiguration config,
    AppDbContext db,
    BotStateService stateService,
    ILogger<TelegramBotService> logger)
{
    private readonly TelegramBotClient _bot = new(config["Telegram:BotToken"]
        ?? throw new InvalidOperationException("Telegram BotToken not configured"));

    public async Task HandleUpdateAsync(Update update)
    {
        try
        {
            if (update.Type == UpdateType.Message && update.Message is { } message)
                await HandleMessageAsync(message);
            else if (update.Type == UpdateType.CallbackQuery && update.CallbackQuery is { } callback)
                await HandleCallbackAsync(callback);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Telegram update handling error");
        }
    }

    // =================================================================
    // MESSAGE HANDLING
    // =================================================================
    private async Task HandleMessageAsync(Message message)
    {
        var chatId = message.Chat.Id.ToString();
        var text = (message.Text ?? "").Trim();

        // 📱 Kontakt qabul qilish
        if (message.Contact is not null)
        {
            await HandleContactAsync(chatId, message.Contact, message.From);
            return;
        }

        // Bot state'iga qarab tekshirish (manzil so'rash, qidiruv va h.k.)
        var state = stateService.Get(chatId);
        if (state.State == BotState.WaitingForSearch && !string.IsNullOrEmpty(text) && !text.StartsWith("/"))
        {
            stateService.Clear(chatId);
            await SearchBooksAsync(chatId, text);
            return;
        }

        if (state.State == BotState.WaitingForAddress && !string.IsNullOrEmpty(text) && !text.StartsWith("/"))
        {
            await HandleAddressAsync(chatId, text);
            return;
        }

        // Telefon raqam matn ko'rinishida
        if (IsPhoneNumber(text))
        {
            await RegisterUserAsync(chatId, NormalizePhone(text),
                $"{message.From?.FirstName} {message.From?.LastName}".Trim());
            return;
        }

        // Komandalar
        switch (text)
        {
            case var s when s.StartsWith("/start"):
                await HandleStartAsync(chatId, message.From);
                return;
            case "📚 Kitoblar":
            case "/kitoblar":
                await ShowCatalogAsync(chatId);
                return;
            case "🔍 Qidirish":
            case "/qidirish":
                await StartSearchAsync(chatId);
                return;
            case "🛒 Savat":
            case "/savat":
                await ShowCartAsync(chatId);
                return;
            case "📋 Buyurtmalarim":
            case "/buyurtmalarim":
                await ShowMyOrdersAsync(chatId);
                return;
            case "👤 Profil":
            case "/profil":
                await ShowProfileAsync(chatId);
                return;
            case "❓ Yordam":
            case "/yordam":
                await SendHelpAsync(chatId);
                return;
        }

        await _bot.SendMessage(chatId, "❓ Menyudan tanlang yoki /start ni bosing.",
            replyMarkup: GetMainMenuKeyboard());
    }

    // =================================================================
    // CALLBACK HANDLING
    // =================================================================
    private async Task HandleCallbackAsync(CallbackQuery callback)
    {
        var chatId = callback.Message!.Chat.Id.ToString();
        var data = callback.Data ?? "";
        var messageId = callback.Message.MessageId;

        try
        {
            if (data.StartsWith("cat:"))
            {
                await ShowBooksByCategoryAsync(chatId, Guid.Parse(data[4..]), messageId);
            }
            else if (data.StartsWith("book:"))
            {
                await ShowBookDetailAsync(chatId, Guid.Parse(data[5..]));
            }
            else if (data.StartsWith("addcart:"))
            {
                await AddToCartAsync(chatId, Guid.Parse(data[8..]), callback.Id);
                return; // AddToCartAsync o'zi javob beradi
            }
            else if (data.StartsWith("rmcart:"))
            {
                await RemoveFromCartAsync(chatId, Guid.Parse(data[7..]));
            }
            else if (data.StartsWith("incqty:"))
            {
                await ChangeCartQuantityAsync(chatId, Guid.Parse(data[7..]), +1);
            }
            else if (data.StartsWith("decqty:"))
            {
                await ChangeCartQuantityAsync(chatId, Guid.Parse(data[7..]), -1);
            }
            else if (data == "checkout")
            {
                await StartCheckoutAsync(chatId);
            }
            else if (data == "confirm_order")
            {
                await ConfirmOrderAsync(chatId);
            }
            else if (data == "cancel_order_flow")
            {
                stateService.Clear(chatId);
                await _bot.SendMessage(chatId, "❌ Buyurtma bekor qilindi.",
                    replyMarkup: GetMainMenuKeyboard());
            }
            else if (data.StartsWith("order:"))
            {
                await ShowOrderDetailAsync(chatId, Guid.Parse(data[6..]));
            }
            else if (data == "backcategories")
            {
                await ShowCatalogAsync(chatId, messageId);
            }

            await TryAnswerCallback(callback.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Callback handle xatosi");
            await TryAnswerCallback(callback.Id, "❌ Xato yuz berdi");
        }
    }

    private async Task TryAnswerCallback(string id, string? text = null, bool alert = false)
    {
        try { await _bot.AnswerCallbackQuery(id, text, showAlert: alert); }
        catch { /* eski callback */ }
    }

    // =================================================================
    // START & REGISTRATION
    // =================================================================
    private async Task HandleStartAsync(string chatId, TgUser? from)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.TelegramId == chatId);

        if (user is null)
        {
            var welcome = """
                👋 *Salom! EduKitob botiga xush kelibsiz!*

                📚 Bu bot orqali siz:
                • O'zbekistondagi barcha ta'lim kitoblarini ko'ringiz
                • Bir necha tugma orqali buyurtma berishingiz
                • Buyurtma holatini kuzatishingiz mumkin

                Davom etish uchun *telefon raqamingizni* ulashing:
                """;

            var kb = new ReplyKeyboardMarkup(
                new KeyboardButton("📱 Telefon raqamni ulashish") { RequestContact = true }
            ) { ResizeKeyboard = true };

            await _bot.SendMessage(chatId, welcome, parseMode: ParseMode.Markdown, replyMarkup: kb);
        }
        else
        {
            await SendMainMenuAsync(chatId, user.FullName);
        }
    }

    private async Task HandleContactAsync(string chatId, Contact contact, TgUser? from)
    {
        var phone = NormalizePhone(contact.PhoneNumber);
        var fullName = $"{contact.FirstName} {contact.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = $"{from?.FirstName} {from?.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName)) fullName = "Telegram User";

        await RegisterUserAsync(chatId, phone, fullName);
    }

    private async Task RegisterUserAsync(string chatId, string phone, string? fullName)
    {
        var existingByTg = await db.Users.FirstOrDefaultAsync(u => u.TelegramId == chatId);
        if (existingByTg is not null)
        {
            await SendMainMenuAsync(chatId, existingByTg.FullName);
            return;
        }

        var existingByPhone = await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (existingByPhone is not null)
        {
            existingByPhone.TelegramId = chatId;
            await db.SaveChangesAsync();
            await _bot.SendMessage(chatId, $"✅ Hisobingiz bog'landi, *{existingByPhone.FullName}*!",
                parseMode: ParseMode.Markdown);
            await SendMainMenuAsync(chatId, existingByPhone.FullName);
            return;
        }

        var newUser = new DomainUser
        {
            FullName = fullName ?? "Telegram User",
            Phone = phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
            Role = UserRole.Mijoz,   // Bot orqali yangi — default Mijoz
            TelegramId = chatId,
            IsActive = true,
            IsVerified = true,
            TrustScore = 100,
        };
        db.Users.Add(newUser);
        await db.SaveChangesAsync();

        await _bot.SendMessage(chatId,
            $"✅ Ro'yxatdan o'tdingiz, *{newUser.FullName}*!\n📱 {phone}",
            parseMode: ParseMode.Markdown);
        await SendMainMenuAsync(chatId, newUser.FullName);
    }

    private static bool IsPhoneNumber(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var digits = new string(text.Where(char.IsDigit).ToArray());
        return digits.Length >= 9 && digits.Length <= 13;
    }

    private static string NormalizePhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 9) digits = "998" + digits;
        return "+" + digits;
    }

    // =================================================================
    // MAIN MENU
    // =================================================================
    private async Task SendMainMenuAsync(string chatId, string fullName)
    {
        await _bot.SendMessage(chatId,
            $"👋 Xush kelibsiz, *{fullName}*!\n\nQuyidagi menyudan tanlang:",
            parseMode: ParseMode.Markdown,
            replyMarkup: GetMainMenuKeyboard());
    }

    private static ReplyKeyboardMarkup GetMainMenuKeyboard()
    {
        return new ReplyKeyboardMarkup([
            [new KeyboardButton("📚 Kitoblar"), new KeyboardButton("🔍 Qidirish")],
            [new KeyboardButton("🛒 Savat"), new KeyboardButton("📋 Buyurtmalarim")],
            [new KeyboardButton("👤 Profil"), new KeyboardButton("❓ Yordam")],
        ]) { ResizeKeyboard = true };
    }

    // =================================================================
    // CATALOG
    // =================================================================
    private async Task ShowCatalogAsync(string chatId, int? editMessageId = null)
    {
        var categories = await db.Categories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Take(12)
            .ToListAsync();

        var buttons = categories
            .Select(c => new[] { InlineKeyboardButton.WithCallbackData(c.Name, $"cat:{c.Id}") })
            .ToArray();

        var markup = new InlineKeyboardMarkup(buttons);
        const string text = "📚 *Kategoriyalar*\n\nKategoriya tanlang:";

        if (editMessageId.HasValue)
            await _bot.EditMessageText(chatId, editMessageId.Value, text, parseMode: ParseMode.Markdown, replyMarkup: markup);
        else
            await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown, replyMarkup: markup);
    }

    private async Task ShowBooksByCategoryAsync(string chatId, Guid categoryId, int messageId)
    {
        var category = await db.Categories.FindAsync(categoryId);
        var books = await db.Books
            .Where(b => b.CategoryId == categoryId && b.IsAvailable)
            .OrderByDescending(b => b.IsFeatured).ThenByDescending(b => b.Rating)
            .Take(15)
            .ToListAsync();

        if (!books.Any())
        {
            await _bot.EditMessageText(chatId, messageId,
                $"❌ '{category?.Name}' kategoriyasida kitoblar yo'q.",
                replyMarkup: new InlineKeyboardMarkup(
                    InlineKeyboardButton.WithCallbackData("◀️ Orqaga", "backcategories")));
            return;
        }

        var buttons = books
            .Select(b => new[] { InlineKeyboardButton.WithCallbackData(
                $"{(b.IsFeatured ? "⭐ " : "")}{b.Title} — {(b.DiscountPrice ?? b.Price):N0} so'm",
                $"book:{b.Id}") })
            .Append(new[] { InlineKeyboardButton.WithCallbackData("◀️ Kategoriyalar", "backcategories") })
            .ToArray();

        await _bot.EditMessageText(chatId, messageId,
            $"📚 *{category?.Name}*\n\nKitobni tanlang:",
            parseMode: ParseMode.Markdown,
            replyMarkup: new InlineKeyboardMarkup(buttons));
    }

    private async Task ShowBookDetailAsync(string chatId, Guid bookId)
    {
        var book = await db.Books
            .Include(b => b.Nashriyot)
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == bookId);

        if (book is null)
        {
            await _bot.SendMessage(chatId, "❌ Kitob topilmadi.");
            return;
        }

        var price = book.DiscountPrice.HasValue
            ? $"~{book.Price:N0}~ *{book.DiscountPrice:N0} so'm*"
            : $"*{book.Price:N0} so'm*";

        var text = $"""
            📖 *{book.Title}*

            ✍️ Muallif: {book.Author ?? "Noma'lum"}
            🏢 Nashriyot: {book.Nashriyot?.Name ?? ""}
            📂 Kategoriya: {book.Category?.Name ?? ""}
            📄 {book.PageCount ?? 0} bet · {book.PublishedYear ?? 0} y.
            ⭐ Reyting: {book.Rating:F1} ({book.ReviewCount} sharh)

            💰 Narx: {price}
            📦 Mavjud: {(book.StockQuantity > 0 ? $"{book.StockQuantity} ta" : "❌ Tugagan")}

            {book.Description ?? ""}
            """;

        var buttons = new List<InlineKeyboardButton[]>();
        if (book.StockQuantity > 0)
            buttons.Add([InlineKeyboardButton.WithCallbackData("🛒 Savatga qo'shish", $"addcart:{book.Id}")]);
        buttons.Add([InlineKeyboardButton.WithCallbackData("◀️ Orqaga", $"cat:{book.CategoryId}")]);

        if (!string.IsNullOrEmpty(book.CoverImageUrl))
        {
            try
            {
                await _bot.SendPhoto(chatId, book.CoverImageUrl, caption: text,
                    parseMode: ParseMode.Markdown, replyMarkup: new InlineKeyboardMarkup(buttons));
                return;
            }
            catch { /* rasm yo'q bo'lsa, faqat matn */ }
        }
        await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown,
            replyMarkup: new InlineKeyboardMarkup(buttons));
    }

    // =================================================================
    // SEARCH
    // =================================================================
    private async Task StartSearchAsync(string chatId)
    {
        stateService.Set(chatId, BotState.WaitingForSearch);
        await _bot.SendMessage(chatId, "🔍 Kitob nomi yoki muallifni yozing:",
            replyMarkup: new ReplyKeyboardRemove());
    }

    private async Task SearchBooksAsync(string chatId, string query)
    {
        var books = await db.Books
            .Where(b => b.IsAvailable && (b.Title.Contains(query) ||
                                          (b.Author != null && b.Author.Contains(query))))
            .OrderByDescending(b => b.Rating)
            .Take(10)
            .ToListAsync();

        if (!books.Any())
        {
            await _bot.SendMessage(chatId, $"❌ '{query}' bo'yicha kitob topilmadi.",
                replyMarkup: GetMainMenuKeyboard());
            return;
        }

        var buttons = books
            .Select(b => new[] { InlineKeyboardButton.WithCallbackData(
                $"{b.Title} — {(b.DiscountPrice ?? b.Price):N0} so'm",
                $"book:{b.Id}") })
            .ToArray();

        await _bot.SendMessage(chatId,
            $"🔍 *Qidiruv natijasi:* {books.Count} ta kitob topildi\n\nKitobni tanlang:",
            parseMode: ParseMode.Markdown,
            replyMarkup: new InlineKeyboardMarkup(buttons));

        await _bot.SendMessage(chatId, "Boshqa funksiyalardan foydalaning:", replyMarkup: GetMainMenuKeyboard());
    }

    // =================================================================
    // CART
    // =================================================================
    private async Task ShowCartAsync(string chatId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        var cart = await db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (cart is null || !cart.Items.Any())
        {
            await _bot.SendMessage(chatId,
                "🛒 *Savatingiz bo'sh*\n\n📚 Kitoblar bo'limidan tanlang yoki 🔍 qidiring.",
                parseMode: ParseMode.Markdown);
            return;
        }

        var text = "🛒 *Sizning savatingiz:*\n\n";
        decimal total = 0;
        var buttons = new List<InlineKeyboardButton[]>();

        foreach (var item in cart.Items)
        {
            var price = item.Book.DiscountPrice ?? item.Book.Price;
            var itemTotal = price * item.Quantity;
            total += itemTotal;
            text += $"📖 *{item.Book.Title}*\n";
            text += $"   {item.Quantity} x {price:N0} = *{itemTotal:N0} so'm*\n\n";

            buttons.Add([
                InlineKeyboardButton.WithCallbackData("➖", $"decqty:{item.Id}"),
                InlineKeyboardButton.WithCallbackData($"{item.Quantity}", "noop"),
                InlineKeyboardButton.WithCallbackData("➕", $"incqty:{item.Id}"),
                InlineKeyboardButton.WithCallbackData("🗑", $"rmcart:{item.Id}"),
            ]);
        }

        text += $"\n💰 *Jami: {total:N0} so'm*";
        text += $"\n🚚 Yetkazish: 15,000 so'm";
        text += $"\n📦 *Umumiy: {total + 15000:N0} so'm*";

        buttons.Add([InlineKeyboardButton.WithCallbackData("✅ Buyurtma berish", "checkout")]);

        await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown,
            replyMarkup: new InlineKeyboardMarkup(buttons));
    }

    private async Task AddToCartAsync(string chatId, Guid bookId, string callbackId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null)
        {
            await TryAnswerCallback(callbackId, "❌ Avval ro'yxatdan o'ting", true);
            return;
        }

        var book = await db.Books.FindAsync(bookId);
        if (book is null || !book.IsAvailable || book.StockQuantity == 0)
        {
            await TryAnswerCallback(callbackId, "❌ Kitob mavjud emas", true);
            return;
        }

        var cart = await db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (cart is null)
        {
            cart = new Cart { UserId = user.Id };
            db.Carts.Add(cart);
        }

        var existing = cart.Items.FirstOrDefault(i => i.BookId == bookId);
        if (existing is not null)
            existing.Quantity++;
        else
            cart.Items.Add(new CartItem { CartId = cart.Id, BookId = bookId, Quantity = 1 });

        await db.SaveChangesAsync();
        await TryAnswerCallback(callbackId, $"✅ '{book.Title}' savatga qo'shildi!");
    }

    private async Task RemoveFromCartAsync(string chatId, Guid itemId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) return;

        var item = await db.CartItems
            .Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == user.Id);
        if (item is null) return;

        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        await ShowCartAsync(chatId);
    }

    private async Task ChangeCartQuantityAsync(string chatId, Guid itemId, int delta)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) return;

        var item = await db.CartItems
            .Include(i => i.Cart)
            .Include(i => i.Book)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == user.Id);
        if (item is null) return;

        var newQty = item.Quantity + delta;
        if (newQty <= 0)
        {
            db.CartItems.Remove(item);
        }
        else if (newQty > item.Book.StockQuantity)
        {
            return;
        }
        else
        {
            item.Quantity = newQty;
        }

        await db.SaveChangesAsync();
        await ShowCartAsync(chatId);
    }

    // =================================================================
    // CHECKOUT / ORDER
    // =================================================================
    private async Task StartCheckoutAsync(string chatId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        var cart = await db.Carts.Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (cart is null || !cart.Items.Any())
        {
            await _bot.SendMessage(chatId, "🛒 Savatingiz bo'sh.");
            return;
        }

        stateService.Set(chatId, BotState.WaitingForAddress);
        await _bot.SendMessage(chatId,
            "📍 *Yetkazish manzilini yozing:*\n\n" +
            "Masalan: Toshkent sh., Yunusobod tumani, Shifokorlar ko'chasi 12-uy",
            parseMode: ParseMode.Markdown,
            replyMarkup: new ReplyKeyboardRemove());
    }

    private async Task HandleAddressAsync(string chatId, string address)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        if (address.Length < 10)
        {
            await _bot.SendMessage(chatId, "❌ Manzil juda qisqa. To'liq manzilni yozing:");
            return;
        }

        stateService.SetData(chatId, "address", address);

        // Buyurtmani ko'rsatish (tasdiqlash uchun)
        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (cart is null) return;

        var text = "📦 *Buyurtmani tasdiqlang:*\n\n";
        decimal total = 0;
        foreach (var item in cart.Items)
        {
            var price = item.Book.DiscountPrice ?? item.Book.Price;
            total += price * item.Quantity;
            text += $"• {item.Book.Title}\n  {item.Quantity} x {price:N0} = {price * item.Quantity:N0} so'm\n";
        }
        text += $"\n📍 *Manzil:* {address}\n";
        text += $"\n💰 Mahsulot: {total:N0} so'm";
        text += $"\n🚚 Yetkazish: 15,000 so'm";
        text += $"\n📦 *Jami: {total + 15000:N0} so'm*";

        var buttons = new InlineKeyboardMarkup([
            [InlineKeyboardButton.WithCallbackData("✅ Tasdiqlash", "confirm_order")],
            [InlineKeyboardButton.WithCallbackData("❌ Bekor qilish", "cancel_order_flow")],
        ]);

        await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown, replyMarkup: buttons);
    }

    private async Task ConfirmOrderAsync(string chatId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        var state = stateService.Get(chatId);
        if (!state.Data.TryGetValue("address", out var address))
        {
            await _bot.SendMessage(chatId, "❌ Manzil topilmadi. Qaytadan boshlang.",
                replyMarkup: GetMainMenuKeyboard());
            return;
        }

        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (cart is null || !cart.Items.Any())
        {
            await _bot.SendMessage(chatId, "❌ Savat bo'sh.");
            return;
        }

        // Buyurtma yaratish
        decimal subTotal = 0;
        var orderItems = new List<OrderItem>();
        foreach (var item in cart.Items)
        {
            var price = item.Book.DiscountPrice ?? item.Book.Price;
            subTotal += price * item.Quantity;
            orderItems.Add(new OrderItem
            {
                BookId = item.BookId,
                Quantity = item.Quantity,
                UnitPrice = price,
                TotalPrice = price * item.Quantity,
            });
            item.Book.StockQuantity -= item.Quantity;
        }

        var order = new Order
        {
            OrderNumber = $"EK-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            UserId = user.Id,
            Status = OrderStatus.Yangi,
            SubTotal = subTotal,
            DeliveryFee = 15000,
            TotalAmount = subTotal + 15000,
            DeliveryAddress = address,
            IsTelegramOrder = true,
            TelegramChatId = chatId,
            Items = orderItems
        };
        db.Orders.Add(order);
        db.CartItems.RemoveRange(cart.Items); // Savatni tozalash
        await db.SaveChangesAsync();

        stateService.Clear(chatId);

        await _bot.SendMessage(chatId,
            $"""
            ✅ *Buyurtma muvaffaqiyatli qabul qilindi!*

            🆔 Raqam: `{order.OrderNumber}`
            💰 Jami: *{order.TotalAmount:N0} so'm*
            📍 Manzil: {order.DeliveryAddress}

            📞 Operator tez orada siz bilan bog'lanadi.
            📋 Buyurtmalarim bo'limidan kuzatishingiz mumkin.
            """,
            parseMode: ParseMode.Markdown,
            replyMarkup: GetMainMenuKeyboard());
    }

    // =================================================================
    // ORDERS
    // =================================================================
    private async Task ShowMyOrdersAsync(string chatId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        var orders = await db.Orders
            .Where(o => o.UserId == user.Id)
            .OrderByDescending(o => o.CreatedAt)
            .Take(10)
            .ToListAsync();

        if (!orders.Any())
        {
            await _bot.SendMessage(chatId, "📋 Sizda hali buyurtmalar yo'q.\n\nKitoblar bo'limidan tanlang!");
            return;
        }

        var buttons = orders
            .Select(o => new[] { InlineKeyboardButton.WithCallbackData(
                $"{GetStatusEmoji(o.Status)} {o.OrderNumber} — {o.TotalAmount:N0} so'm",
                $"order:{o.Id}") })
            .ToArray();

        await _bot.SendMessage(chatId,
            $"📋 *Sizning buyurtmalaringiz* ({orders.Count} ta):",
            parseMode: ParseMode.Markdown,
            replyMarkup: new InlineKeyboardMarkup(buttons));
    }

    private async Task ShowOrderDetailAsync(string chatId, Guid orderId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) return;

        var order = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == user.Id);
        if (order is null) return;

        var text = $"📦 *Buyurtma {order.OrderNumber}*\n\n";
        text += $"📅 Sana: {order.CreatedAt:dd.MM.yyyy HH:mm}\n";
        text += $"{GetStatusEmoji(order.Status)} Holat: *{order.Status}*\n\n";
        text += "*Mahsulotlar:*\n";
        foreach (var item in order.Items)
            text += $"• {item.Book.Title} — {item.Quantity} x {item.UnitPrice:N0} so'm\n";
        text += $"\n📍 Manzil: {order.DeliveryAddress}\n";
        text += $"💰 Mahsulot: {order.SubTotal:N0} so'm\n";
        text += $"🚚 Yetkazish: {order.DeliveryFee:N0} so'm\n";
        text += $"📦 *Jami: {order.TotalAmount:N0} so'm*";

        await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown);
    }

    // =================================================================
    // PROFILE
    // =================================================================
    private async Task ShowProfileAsync(string chatId)
    {
        var user = await GetUserByTelegramAsync(chatId);
        if (user is null) { await NotRegisteredAsync(chatId); return; }

        var ordersCount = await db.Orders.CountAsync(o => o.UserId == user.Id);
        var totalSpent = await db.Orders
            .Where(o => o.UserId == user.Id && o.Status != OrderStatus.Bekor_qilindi)
            .SumAsync(o => o.TotalAmount);

        var text = $"""
            👤 *Profilim*

            📝 Ism: *{user.FullName}*
            📱 Telefon: {user.Phone}
            🎭 Rol: {user.Role}
            ✅ Tasdiqlangan: {(user.IsVerified ? "Ha" : "Yo'q")}

            📊 *Statistika:*
            📋 Buyurtmalar: *{ordersCount}* ta
            💰 Sotib olingan: *{totalSpent:N0}* so'm

            📅 Ro'yxatdan o'tgan: {user.CreatedAt:dd.MM.yyyy}
            """;

        await _bot.SendMessage(chatId, text, parseMode: ParseMode.Markdown);
    }

    // =================================================================
    // HELP
    // =================================================================
    private async Task SendHelpAsync(string chatId)
    {
        var help = """
            ❓ *EduKitob Bot — Yordam*

            🤖 *Imkoniyatlar:*
            📚 *Kitoblar* — Kategoriyalar bo'yicha kitoblar
            🔍 *Qidirish* — Kitob nomi yoki muallif bo'yicha
            🛒 *Savat* — Tanlangan kitoblar
            📋 *Buyurtmalarim* — Tarix va holat
            👤 *Profil* — Mening ma'lumotlarim

            📞 *Aloqa:* @edukitob_support
            🌐 *Sayt:* edukitob.uz

            ⚙️ Komandalar:
            /start — Boshlash
            /kitoblar /qidirish /savat
            /buyurtmalarim /profil /yordam
            """;

        await _bot.SendMessage(chatId, help, parseMode: ParseMode.Markdown);
    }

    // =================================================================
    // HELPERS
    // =================================================================
    private async Task<DomainUser?> GetUserByTelegramAsync(string chatId)
        => await db.Users.FirstOrDefaultAsync(u => u.TelegramId == chatId);

    private async Task NotRegisteredAsync(string chatId)
        => await _bot.SendMessage(chatId, "❌ Avval ro'yxatdan o'ting: /start");

    private static string GetStatusEmoji(OrderStatus status) => status switch
    {
        OrderStatus.Yangi => "🆕",
        OrderStatus.Tasdiqlangan => "✅",
        OrderStatus.Yig_ilmoqda => "📦",
        OrderStatus.YetkazilmOqda => "🚚",
        OrderStatus.Yetkazildi => "🏁",
        OrderStatus.Bekor_qilindi => "❌",
        OrderStatus.Qaytarildi => "↩️",
        _ => "❓"
    };

    public async Task SendOrderNotificationAsync(string telegramChatId, string orderNumber, string status)
    {
        var text = $"📦 Buyurtma `{orderNumber}` holati: *{status}*";
        await _bot.SendMessage(telegramChatId, text, parseMode: ParseMode.Markdown);
    }
}

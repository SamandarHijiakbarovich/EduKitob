using EduKitob.Application.Common;
using EduKitob.Application.DTOs.Orders;
using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Entities;
using EduKitob.Domain.Enums;
using EduKitob.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduKitob.Infrastructure.Services;

public class OrderService(AppDbContext db, IAuditService audit, INotificationService notify) : IOrderService
{
    private const decimal DeliveryFeeDefault = 15000m;

    public async Task<Result<OrderDto>> CreateOrderAsync(Guid userId, CreateOrderDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return Result<OrderDto>.NotFound("Foydalanuvchi topilmadi");

        var bookIds = dto.Items.Select(i => i.BookId).ToList();
        var books = await db.Books
            .Where(b => bookIds.Contains(b.Id) && b.IsAvailable)
            .ToListAsync(ct);

        if (books.Count != dto.Items.Count)
            return Result<OrderDto>.Failure("Ba'zi kitoblar topilmadi yoki mavjud emas");

        var orderItems = new List<OrderItem>();
        decimal subTotal = 0;

        foreach (var item in dto.Items)
        {
            var book = books.First(b => b.Id == item.BookId);
            if (book.StockQuantity < item.Quantity)
                return Result<OrderDto>.Failure($"'{book.Title}' kitobidan yetarli miqdor yo'q");

            var unitPrice = book.DiscountPrice ?? book.Price;
            var totalPrice = unitPrice * item.Quantity;
            subTotal += totalPrice;

            orderItems.Add(new OrderItem
            {
                BookId = book.Id,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                TotalPrice = totalPrice
            });

            book.StockQuantity -= item.Quantity;
        }

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            UserId = userId,
            DillerId = dto.DillerId,
            Status = OrderStatus.Yangi,
            SubTotal = subTotal,
            DeliveryFee = DeliveryFeeDefault,
            TotalAmount = subTotal + DeliveryFeeDefault,
            DeliveryAddress = dto.DeliveryAddress,
            AddressId = dto.AddressId,
            Note = dto.Note,
            Items = orderItems
        };

        db.Orders.Add(order);
        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = OrderStatus.Yangi,
            NewStatus = OrderStatus.Yangi,
            Comment = "Buyurtma yaratildi",
            ChangedByUserId = userId
        });

        await db.SaveChangesAsync(ct);
        await audit.LogAsync("OrderCreated", "Order", order.Id,
            $"Yangi buyurtma: {order.OrderNumber} ({order.TotalAmount:N0} so'm)",
            newValue: new { order.OrderNumber, order.TotalAmount, ItemCount = orderItems.Count },
            userId: userId, ct: ct);
        return Result<OrderDto>.Created(await LoadOrderDtoAsync(order.Id, ct));
    }

    public async Task<Result<OrderDto>> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await LoadOrderDtoAsync(id, ct);
        return order is null
            ? Result<OrderDto>.NotFound("Buyurtma topilmadi")
            : Result<OrderDto>.Success(order);
    }

    public async Task<Result<OrderDto>> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, ct);
        if (order is null) return Result<OrderDto>.NotFound("Buyurtma topilmadi");
        return Result<OrderDto>.Success(await LoadOrderDtoAsync(order.Id, ct));
    }

    public async Task<Result<PagedResult<OrderListDto>>> GetOrdersAsync(OrderFilterDto filter, CancellationToken ct = default)
    {
        var query = db.Orders.Include(o => o.User).AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(o => o.Status == filter.Status);

        if (filter.UserId.HasValue)
            query = query.Where(o => o.UserId == filter.UserId);

        if (filter.DillerId.HasValue)
            query = query.Where(o => o.DillerId == filter.DillerId);

        if (filter.FromDate.HasValue)
            query = query.Where(o => o.CreatedAt >= filter.FromDate);

        if (filter.ToDate.HasValue)
            query = query.Where(o => o.CreatedAt <= filter.ToDate);

        if (filter.IsTelegramOrder.HasValue)
            query = query.Where(o => o.IsTelegramOrder == filter.IsTelegramOrder);

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(o => o.OrderNumber.Contains(filter.Search) ||
                                     o.User.Phone.Contains(filter.Search) ||
                                     o.User.FullName.Contains(filter.Search));

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Include(o => o.Items)
            .Select(o => new OrderListDto(
                o.Id, o.OrderNumber, o.Status, GetStatusLabel(o.Status),
                o.TotalAmount, o.Items.Count, o.User.FullName, o.User.Phone,
                o.IsTelegramOrder, o.PaymentMethod, o.PaymentStatus,
                GetPaymentStatusLabel(o.PaymentStatus), o.PaymentReceiptUrl,
                o.CreatedAt, o.TrackingNumber
            ))
            .ToListAsync(ct);

        return Result<PagedResult<OrderListDto>>.Success(new PagedResult<OrderListDto>
        {
            Items = items, TotalCount = total, Page = filter.Page, PageSize = filter.PageSize
        });
    }

    public async Task<Result<PagedResult<OrderListDto>>> GetUserOrdersAsync(Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        var filter = new OrderFilterDto(UserId: userId, Page: page, PageSize: pageSize);
        return await GetOrdersAsync(filter, ct);
    }

    public async Task<Result<OrderDto>> UpdateStatusAsync(Guid id, UpdateOrderStatusDto dto, Guid changedByUserId, CancellationToken ct = default)
    {
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return Result<OrderDto>.NotFound("Buyurtma topilmadi");

        var history = new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = dto.Status,
            Comment = dto.Comment,
            ChangedByUserId = changedByUserId
        };

        order.Status = dto.Status;
        if (dto.TrackingNumber is not null) order.TrackingNumber = dto.TrackingNumber;
        if (dto.Status == OrderStatus.Yetkazildi) order.DeliveredAt = DateTime.UtcNow;

        db.OrderStatusHistories.Add(history);
        await db.SaveChangesAsync(ct);
        await audit.LogAsync("OrderStatusChanged", "Order", order.Id,
            $"#{order.OrderNumber}: {history.OldStatus} → {history.NewStatus}",
            oldValue: history.OldStatus.ToString(), newValue: history.NewStatus.ToString(),
            userId: changedByUserId, ct: ct);

        // Mijozga xabar yuborish (Telegram yoki SMS)
        try
        {
            await notify.NotifyOrderStatusChangedAsync(
                order.UserId, order.OrderNumber,
                history.OldStatus, history.NewStatus,
                order.TrackingNumber, ct);
        }
        catch { /* notify xatosi orderga ta'sir qilmasligi kerak */ }

        return Result<OrderDto>.Success(await LoadOrderDtoAsync(id, ct));
    }

    public async Task<Result<bool>> CancelOrderAsync(Guid id, Guid userId, string reason, CancellationToken ct = default)
    {
        var order = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order is null) return Result<bool>.NotFound("Buyurtma topilmadi");
        if (order.UserId != userId) return Result<bool>.Forbidden();

        if (order.Status is OrderStatus.Yetkazildi or OrderStatus.Bekor_qilindi)
            return Result<bool>.Failure("Bu buyurtmani bekor qilib bo'lmaydi");

        // Stokni qaytarish
        foreach (var item in order.Items)
            item.Book.StockQuantity += item.Quantity;

        order.Status = OrderStatus.Bekor_qilindi;
        order.CancelledAt = DateTime.UtcNow;
        order.CancelReason = reason;

        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = OrderStatus.Bekor_qilindi,
            Comment = reason,
            ChangedByUserId = userId
        });

        await db.SaveChangesAsync(ct);
        return Result<bool>.Success(true);
    }

    public async Task<Result<OrderDto>> CreateTelegramOrderAsync(string telegramChatId, CreateOrderDto dto, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.TelegramId == telegramChatId, ct);
        if (user is null) return Result<OrderDto>.NotFound("Telegram foydalanuvchi topilmadi. Avval ro'yxatdan o'ting.");

        var result = await CreateOrderAsync(user.Id, dto, ct);
        if (!result.IsSuccess) return result;

        var order = await db.Orders.FindAsync([result.Data!.Id], ct);
        if (order is not null)
        {
            order.IsTelegramOrder = true;
            order.TelegramChatId = telegramChatId;
            await db.SaveChangesAsync(ct);
        }

        return result;
    }

    private async Task<OrderDto> LoadOrderDtoAsync(Guid orderId, CancellationToken ct)
    {
        var o = await db.Orders
            .Include(o => o.User)
            .Include(o => o.Diller).ThenInclude(d => d!.User)
            .Include(o => o.Items).ThenInclude(i => i.Book).ThenInclude(b => b.Nashriyot)
            .FirstAsync(o => o.Id == orderId, ct);

        return new OrderDto(
            o.Id, o.OrderNumber, o.Status, GetStatusLabel(o.Status),
            o.SubTotal, o.DeliveryFee, o.DiscountAmount, o.TotalAmount,
            o.DeliveryAddress, o.Note, o.TrackingNumber, o.IsTelegramOrder,
            o.PaymentMethod, o.PaymentStatus, GetPaymentStatusLabel(o.PaymentStatus),
            o.PaymentReceiptUrl, o.PaidAt,
            o.User.FullName, o.User.Phone,
            o.Diller?.BusinessName,
            o.Items.Select(i => new OrderItemDto(
                i.BookId, i.Book.Title, i.Book.CoverImageUrl,
                i.Book.Nashriyot?.Name ?? "",
                i.Quantity, i.UnitPrice, i.TotalPrice
            )).ToList(),
            o.CreatedAt, o.DeliveredAt
        );
    }

    private static string GenerateOrderNumber()
    {
        var now = DateTime.UtcNow;
        return $"EK-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
    }

    private static string GetStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.Yangi => "Yangi",
        OrderStatus.Tasdiqlangan => "Tasdiqlangan",
        OrderStatus.Yig_ilmoqda => "Yig'ilmoqda",
        OrderStatus.YetkazilmOqda => "Yetkazilmoqda",
        OrderStatus.Yetkazildi => "Yetkazildi",
        OrderStatus.Bekor_qilindi => "Bekor qilindi",
        OrderStatus.Qaytarildi => "Qaytarildi",
        _ => "Noma'lum"
    };

    private static string GetPaymentStatusLabel(PaymentStatus status) => status switch
    {
        PaymentStatus.Kutilmoqda => "To'lov kutilmoqda",
        PaymentStatus.TasdiqKutilmoqda => "Tasdiq kutilmoqda",
        PaymentStatus.Tolangan => "To'langan",
        PaymentStatus.BekorQilindi => "Bekor qilindi",
        _ => "Noma'lum"
    };
}

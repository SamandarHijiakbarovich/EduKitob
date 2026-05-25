using EduKitob.Application.Common;
using EduKitob.Application.DTOs.Orders;
using EduKitob.Domain.Enums;

namespace EduKitob.Application.Services.Interfaces;

public interface IOrderService
{
    Task<Result<OrderDto>> CreateOrderAsync(Guid userId, CreateOrderDto dto, CancellationToken ct = default);
    Task<Result<OrderDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<OrderDto>> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);
    Task<Result<PagedResult<OrderListDto>>> GetOrdersAsync(OrderFilterDto filter, CancellationToken ct = default);
    Task<Result<PagedResult<OrderListDto>>> GetUserOrdersAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<Result<OrderDto>> UpdateStatusAsync(Guid id, UpdateOrderStatusDto dto, Guid changedByUserId, CancellationToken ct = default);
    Task<Result<bool>> CancelOrderAsync(Guid id, Guid userId, string reason, CancellationToken ct = default);
    Task<Result<OrderDto>> CreateTelegramOrderAsync(string telegramChatId, CreateOrderDto dto, CancellationToken ct = default);
}

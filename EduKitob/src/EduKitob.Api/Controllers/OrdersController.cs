using EduKitob.Application.DTOs.Orders;
using EduKitob.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduKitob.Api.Controllers;

[Authorize]
[Tags("Orders")]
public class OrdersController(IOrderService orderService) : BaseController
{
    /// <summary>Yangi buyurtma yaratish</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto, CancellationToken ct)
        => ToResponse(await orderService.CreateOrderAsync(CurrentUserId, dto, ct));

    /// <summary>Mening buyurtmalarim</summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => ToResponse(await orderService.GetUserOrdersAsync(CurrentUserId, page, pageSize, ct));

    /// <summary>Buyurtmani ID bo'yicha olish</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => ToResponse(await orderService.GetByIdAsync(id, ct));

    /// <summary>Buyurtmani raqami bo'yicha olish</summary>
    [HttpGet("number/{orderNumber}")]
    public async Task<IActionResult> GetByNumber(string orderNumber, CancellationToken ct)
        => ToResponse(await orderService.GetByOrderNumberAsync(orderNumber, ct));

    /// <summary>Buyurtmani bekor qilish</summary>
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelOrderRequest request, CancellationToken ct)
        => ToResponse(await orderService.CancelOrderAsync(id, CurrentUserId, request.Reason, ct));

    /// <summary>Barcha buyurtmalar (Admin/Diller)</summary>
    [Authorize(Roles = "Admin,Diller")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] OrderFilterDto filter, CancellationToken ct)
        => ToResponse(await orderService.GetOrdersAsync(filter, ct));

    /// <summary>Buyurtma holatini o'zgartirish (Admin/Diller)</summary>
    [Authorize(Roles = "Admin,Diller")]
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateOrderStatusDto dto, CancellationToken ct)
        => ToResponse(await orderService.UpdateStatusAsync(id, dto, CurrentUserId, ct));
}

public record CancelOrderRequest(string Reason);

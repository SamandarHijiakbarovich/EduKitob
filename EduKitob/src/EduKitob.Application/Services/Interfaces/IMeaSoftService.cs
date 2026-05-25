using EduKitob.Domain.Enums;

namespace EduKitob.Application.Services.Interfaces;

/// <summary>
/// MeaSoft Courier API integratsiyasi (https://home.courierexe.ru/api).
/// XML over HTTPS POST. Avtorizatsiya: login + pass.
/// </summary>
public interface IMeaSoftService
{
    /// <summary>Kuryer xizmatida yangi buyurtma yaratish (neworder)</summary>
    Task<MeaSoftCreateResult> CreateOrderAsync(MeaSoftCreateOrderRequest request, CancellationToken ct = default);

    /// <summary>Mavjud buyurtma statusini olish (statusreq)</summary>
    Task<MeaSoftStatusResult> GetStatusAsync(string trackingNumber, CancellationToken ct = default);
}

public record MeaSoftCreateOrderRequest(
    string OrderNumber,
    string SenderName,
    string SenderPhone,
    string SenderAddress,
    string ReceiverName,
    string ReceiverPhone,
    string ReceiverAddress,
    string CityName,
    decimal Weight,
    decimal DeclaredValue,
    decimal PaymentSum,
    string? Comment = null
);

public record MeaSoftCreateResult(
    bool Success,
    string? TrackingNumber,
    string? ErrorCode,
    string? ErrorMessage = null
);

public record MeaSoftStatusResult(
    string TrackingNumber,
    string RawStatus,
    OrderStatus MappedStatus,
    DateTime LastUpdate,
    string? StatusComment = null
);

using System.Net.Http.Headers;
using System.Text;
using System.Xml.Linq;
using EduKitob.Application.Services.Interfaces;
using EduKitob.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EduKitob.Infrastructure.Services.Delivery;

/// <summary>
/// MeaSoft Courier API klienti.
/// Sozlamalar (appsettings.json):
///   "MeaSoft": {
///     "BaseUrl": "https://home.courierexe.ru/api/",
///     "Login":   "your-login",
///     "Pass":    "your-password",
///     "Extra":   ""
///   }
/// Agar Login bo'sh bo'lsa MOCK rejimda ishlaydi.
/// </summary>
public class MeaSoftService(
    IConfiguration config,
    IHttpClientFactory httpFactory,
    ILogger<MeaSoftService> logger) : IMeaSoftService
{
    private readonly string _baseUrl = (config["MeaSoft:BaseUrl"] ?? "https://home.courierexe.ru/api/").TrimEnd('/') + "/";
    private readonly string? _login = config["MeaSoft:Login"];
    private readonly string? _pass = config["MeaSoft:Pass"];
    private readonly string _extra = config["MeaSoft:Extra"] ?? "";

    private bool IsMockMode =>
        string.IsNullOrWhiteSpace(_login) ||
        string.IsNullOrWhiteSpace(_pass) ||
        _login.StartsWith("YOUR_");

    // ───────────────────────── CREATE ─────────────────────────

    public async Task<MeaSoftCreateResult> CreateOrderAsync(MeaSoftCreateOrderRequest req, CancellationToken ct = default)
    {
        if (IsMockMode)
        {
            await Task.Delay(80, ct);
            var mockTracking = $"MS{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
            logger.LogInformation("MeaSoft MOCK: order {Order} → tracking {T}", req.OrderNumber, mockTracking);
            return new MeaSoftCreateResult(true, mockTracking, null);
        }

        try
        {
            var xml = BuildCreateOrderXml(req);
            var response = await PostXmlAsync("neworder", xml, ct);

            // Javob struktura (taxminiy MeaSoft format):
            // <answer>
            //   <order ordernumber="OUR" courierordernumber="MS-12345"/>
            //   <error code="0" descr=""/>
            // </answer>
            var error = response.Descendants("error").FirstOrDefault();
            var errorCode = error?.Attribute("code")?.Value;
            var errorMsg = error?.Attribute("descr")?.Value;

            if (!string.IsNullOrEmpty(errorCode) && errorCode != "0")
            {
                logger.LogWarning("MeaSoft neworder xato: {Code} — {Msg}", errorCode, errorMsg);
                return new MeaSoftCreateResult(false, null, errorCode, errorMsg);
            }

            var courierNum = response.Descendants("order")
                .FirstOrDefault()
                ?.Attribute("courierordernumber")?.Value;

            return new MeaSoftCreateResult(true, courierNum, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MeaSoft CreateOrder exception");
            return new MeaSoftCreateResult(false, null, "EXCEPTION", ex.Message);
        }
    }

    // ───────────────────────── STATUS ─────────────────────────

    public async Task<MeaSoftStatusResult> GetStatusAsync(string trackingNumber, CancellationToken ct = default)
    {
        if (IsMockMode)
        {
            await Task.Delay(40, ct);
            // Mock: tracking number'ning oxirgi raqamiga qarab status
            var lastDigit = trackingNumber.Where(char.IsDigit).LastOrDefault();
            var rawStatus = (lastDigit - '0') switch
            {
                <= 2 => "NEW",
                <= 4 => "ACCEPTED",
                <= 6 => "DELIVERY",
                <= 8 => "COMPLETE",
                _    => "CANCELED",
            };
            return new MeaSoftStatusResult(
                trackingNumber, rawStatus, MapStatus(rawStatus),
                DateTime.UtcNow, $"Mock status: {rawStatus}");
        }

        try
        {
            var xml = BuildStatusRequestXml(trackingNumber);
            var response = await PostXmlAsync("statusreq", xml, ct);

            // <answer>
            //   <order courierordernumber="MS-1234" status="DELIVERY" statusdate="2025-01-01 10:00"/>
            // </answer>
            var order = response.Descendants("order").FirstOrDefault();
            if (order is null)
                return new MeaSoftStatusResult(trackingNumber, "UNKNOWN", OrderStatus.Yangi, DateTime.UtcNow);

            var rawStatus = order.Attribute("status")?.Value ?? "UNKNOWN";
            var statusDate = order.Attribute("statusdate")?.Value;
            var dt = DateTime.TryParse(statusDate, out var d) ? d : DateTime.UtcNow;

            return new MeaSoftStatusResult(
                trackingNumber, rawStatus, MapStatus(rawStatus), dt, order.Attribute("statusdescr")?.Value);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "MeaSoft GetStatus exception");
            return new MeaSoftStatusResult(trackingNumber, "ERROR", OrderStatus.Yangi, DateTime.UtcNow, ex.Message);
        }
    }

    // ───────────────────────── XML BUILDERS ─────────────────────────

    private XElement BuildAuth() =>
        new("auth",
            new XAttribute("login", _login ?? ""),
            new XAttribute("pass", _pass ?? ""),
            new XAttribute("extra", _extra));

    private XDocument BuildCreateOrderXml(MeaSoftCreateOrderRequest r) =>
        new(new XElement("neworder",
            BuildAuth(),
            new XElement("order",
                new XAttribute("ordernumber", r.OrderNumber),
                new XElement("sender",
                    new XAttribute("name", r.SenderName),
                    new XAttribute("phone", r.SenderPhone),
                    new XElement("address", r.SenderAddress)),
                new XElement("receiver",
                    new XAttribute("name", r.ReceiverName),
                    new XAttribute("phone", r.ReceiverPhone),
                    new XAttribute("city", r.CityName),
                    new XElement("address", r.ReceiverAddress)),
                new XElement("weight", r.Weight.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)),
                new XElement("inshprice", r.DeclaredValue.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                new XElement("paymentsum", r.PaymentSum.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
                string.IsNullOrEmpty(r.Comment) ? null : new XElement("comment", r.Comment)
            )));

    private XDocument BuildStatusRequestXml(string trackingNumber) =>
        new(new XElement("statusreq",
            BuildAuth(),
            new XElement("order",
                new XAttribute("courierordernumber", trackingNumber))));

    // ───────────────────────── HTTP ─────────────────────────

    private async Task<XElement> PostXmlAsync(string endpoint, XDocument body, CancellationToken ct)
    {
        using var client = httpFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(30);

        var xmlString = body.Declaration?.ToString() ?? "<?xml version=\"1.0\" encoding=\"UTF-8\"?>";
        xmlString += "\n" + body.ToString();

        using var content = new StringContent(xmlString, Encoding.UTF8, "application/xml");
        var resp = await client.PostAsync(_baseUrl + endpoint, content, ct);
        var responseText = await resp.Content.ReadAsStringAsync(ct);

        logger.LogDebug("MeaSoft {Endpoint} HTTP {Status}: {Resp}", endpoint, resp.StatusCode, responseText);
        resp.EnsureSuccessStatusCode();

        return XDocument.Parse(responseText).Root
            ?? throw new InvalidOperationException("Bo'sh javob");
    }

    // ───────────────────────── STATUS MAPPING ─────────────────────────

    public static OrderStatus MapStatus(string raw) => raw.ToUpperInvariant() switch
    {
        "NEW" or "ACCEPTED" => OrderStatus.Yig_ilmoqda,
        "DELIVERY"          => OrderStatus.YetkazilmOqda,
        "COMPLETE"          => OrderStatus.Yetkazildi,
        "CANCELED"          => OrderStatus.Bekor_qilindi,
        "RETURNING" or "RETURNED" => OrderStatus.Qaytarildi,
        _                   => OrderStatus.Yangi,
    };
}

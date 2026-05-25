using EduKitob.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Telegram.Bot.Types;

namespace EduKitob.Api.Controllers;

[Tags("Telegram")]
public class TelegramController(TelegramBotService botService, IConfiguration config) : BaseController
{
    /// <summary>Telegram webhook endpoint</summary>
    [HttpPost("webhook/{secretToken}")]
    public async Task<IActionResult> Webhook(string secretToken, [FromBody] Update update, CancellationToken ct)
    {
        var expected = config["Telegram:WebhookSecret"];
        if (secretToken != expected) return Unauthorized();

        await botService.HandleUpdateAsync(update);
        return Ok();
    }
}

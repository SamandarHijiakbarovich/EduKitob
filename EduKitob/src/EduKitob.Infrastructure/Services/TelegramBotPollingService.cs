using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace EduKitob.Infrastructure.Services;

/// <summary>
/// Telegram bot Long Polling rejimida ishlaydi (webhook kerak emas).
/// Lokal kompyuterda yoki webhook qiyin bo'lgan joyda ishlatish uchun.
/// </summary>
public class TelegramBotPollingService(
    IConfiguration config,
    IServiceProvider services,
    ILogger<TelegramBotPollingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var token = config["Telegram:BotToken"];
        if (string.IsNullOrEmpty(token) || token.StartsWith("YOUR_"))
        {
            logger.LogWarning("Telegram bot token sozlanmagan — polling o'chirilgan");
            return;
        }

        var bot = new TelegramBotClient(token);

        // Webhook bo'lsa, polling ishga tushishidan oldin uni o'chirish kerak
        try
        {
            await bot.DeleteWebhook(dropPendingUpdates: true, cancellationToken: stoppingToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Webhook o'chirib bo'lmadi");
        }

        var me = await bot.GetMe(stoppingToken);
        logger.LogInformation("🤖 Telegram bot ishga tushdi: @{Username} ({Id})", me.Username, me.Id);

        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery, UpdateType.MyChatMember]
        };

        bot.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            receiverOptions: receiverOptions,
            cancellationToken: stoppingToken
        );

        // Cancellation kutamiz
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
    {
        try
        {
            // Har bir update uchun yangi scope (DbContext scope kerak)
            using var scope = services.CreateScope();
            var botService = scope.ServiceProvider.GetRequiredService<TelegramBotService>();
            await botService.HandleUpdateAsync(update);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Telegram update handle xatosi");
        }
    }

    private Task HandleErrorAsync(ITelegramBotClient bot, Exception ex, CancellationToken ct)
    {
        logger.LogError(ex, "Telegram polling xatosi");
        return Task.CompletedTask;
    }
}

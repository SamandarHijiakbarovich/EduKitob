using Microsoft.Extensions.Caching.Memory;

namespace EduKitob.Infrastructure.Services;

public enum BotState
{
    None,
    WaitingForSearch,
    WaitingForAddress,
    WaitingForOrderNote
}

public class BotStateData
{
    public BotState State { get; set; }
    public string? DeliveryAddress { get; set; }
    public Dictionary<string, string> Data { get; set; } = new();
}

/// <summary>Bot konversatsiya state'ini saqlash (FSM)</summary>
public class BotStateService(IMemoryCache cache)
{
    private static readonly TimeSpan StateLifetime = TimeSpan.FromMinutes(10);

    public BotStateData Get(string chatId)
        => cache.GetOrCreate($"botstate:{chatId}", _ => new BotStateData())!;

    public void Set(string chatId, BotState state)
    {
        var data = Get(chatId);
        data.State = state;
        cache.Set($"botstate:{chatId}", data, StateLifetime);
    }

    public void SetData(string chatId, string key, string value)
    {
        var data = Get(chatId);
        data.Data[key] = value;
        cache.Set($"botstate:{chatId}", data, StateLifetime);
    }

    public void Clear(string chatId) => cache.Remove($"botstate:{chatId}");
}

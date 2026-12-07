using Microsoft.JSInterop;

namespace EventManagement.Web.Services;

/// <summary>The API speaks UTC; this converts to/from the browser's local time zone.</summary>
public class ClientTime(IJSRuntime js)
{
    public TimeSpan Offset { get; private set; } = TimeSpan.Zero;

    public async Task InitAsync()
    {
        try
        {
            var minutesBehindUtc = await js.InvokeAsync<int>("eventApp.tzOffsetMinutes");
            Offset = TimeSpan.FromMinutes(-minutesBehindUtc);
        }
        catch { Offset = TimeSpan.Zero; }
    }

    public DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(Offset);

    public DateTime ToUtc(DateTime local) => DateTime.SpecifyKind(local - Offset, DateTimeKind.Utc);

    public string Format(DateTime utc) => ToLocal(utc).ToString("ddd, dd MMM yyyy HH:mm");
}

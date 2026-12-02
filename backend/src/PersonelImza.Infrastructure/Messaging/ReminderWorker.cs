using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PersonelImza.Application;

namespace PersonelImza.Infrastructure.Messaging;

/// <summary>Saatte bir otomatik hatırlatmaları gönderir (Reminders:Enabled=false ile kapatılır).</summary>
public class ReminderWorker(IServiceScopeFactory scopes, Microsoft.Extensions.Configuration.IConfiguration config, ILogger<ReminderWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (!config.GetValue("Reminders:Enabled", true)) return;
        await Task.Delay(TimeSpan.FromMinutes(1), stop);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var sent = await scope.ServiceProvider.GetRequiredService<ReminderService>().RunAsync(stop);
                if (sent > 0) log.LogInformation("{Count} otomatik hatırlatma gönderildi", sent);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Otomatik hatırlatma hatası");
            }
        } while (await timer.WaitForNextTickAsync(stop));
    }
}

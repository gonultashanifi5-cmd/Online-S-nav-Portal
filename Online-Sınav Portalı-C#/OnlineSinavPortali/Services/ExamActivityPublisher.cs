using Microsoft.AspNetCore.SignalR;
using OnlineSinavPortali.Hubs;

namespace OnlineSinavPortali.Services;

public sealed class ExamActivityPublisher(IHubContext<ExamActivityHub, IExamActivityClient> hub, ILogger<ExamActivityPublisher> logger)
{
    public async Task NotifyAsync()
    {
        try
        {
            await hub.Clients.All.ActivityChanged();
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Yönetici paneline sınav güncellemesi gönderilemedi.");
        }
    }
}

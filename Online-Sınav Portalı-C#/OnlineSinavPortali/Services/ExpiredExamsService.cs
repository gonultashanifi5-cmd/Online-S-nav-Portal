using OnlineSinavPortali.Repositories;

namespace OnlineSinavPortali.Services;

public sealed class ExpiredExamsService(IServiceScopeFactory scopeFactory, ILogger<ExpiredExamsService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<StudentExamRepository>()
                    .FinalizeExpiredAsync(cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Süresi dolan sınav denemeleri teslim edilemedi.");
            }
        }
    }
}

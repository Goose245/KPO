using Microsoft.EntityFrameworkCore;
using PaymentsService.Data;
using PaymentsService.Services;
namespace PaymentsService.Messaging;

public class InboxProcessor : BackgroundService {
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<InboxProcessor> _logger;
    public InboxProcessor(IServiceScopeFactory scopeFactory, ILogger<InboxProcessor> logger) {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                await ProcessMessagesAsync(stoppingToken);

                await Task.Delay(1000, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested) {
                _logger.LogError(ex, "Failed to process inbox messages");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task ProcessMessagesAsync(CancellationToken cancellationToken) {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var messageIds = await context.InboxMessages.AsNoTracking().Where(x => x.ProcessedAt == null).OrderBy(x => x.ReceivedAt).Take(50).Select(x => x.Id).ToListAsync(cancellationToken);
        foreach (var messageId in messageIds) {
            try {
                using var paymentScope = _scopeFactory.CreateScope();
                var paymentService = paymentScope.ServiceProvider.GetRequiredService<PaymentService>();
                await paymentService.ProcessPaymentAsync(messageId,cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested) {
                _logger.LogError(ex,"Failed to process payment {MessageId}",messageId);
            }
        }
    }
}
using EventsWeb.Core.Enums;
using EventsWeb.Core.Interface;
using EventsWeb.Services.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace EventsWeb.Api.Background
{
    public sealed class BookingBackgroundService(
        ILogger<BookingBackgroundService> logger, IServiceScopeFactory scopeFactory) : BackgroundService
    {
        private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(2);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Фоновый сервис обработки бронирований запущен");
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        Guid[] pendingIds = await this.GetPendingIdsAsync(stoppingToken);
                        if (pendingIds.Length > 0)
                        {
                            await Task.WhenAll(pendingIds.Select(id => this.ProcessBookingAsync(id, stoppingToken)));
                            continue;
                        }
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        logger.LogError(ex, "Ошибка выполнения обработки бронирований");
                    }

                    await Task.Delay(PollingInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            finally
            {
                logger.LogInformation("Фоновый сервис обработки бронирований остановлен");
            }
        }

        private async Task<Guid[]> GetPendingIdsAsync(CancellationToken stoppingToken)
        {
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return await context.Bookings
                .Where(booking => booking.Status == BookingStatus.Pending)
                .Select(booking => booking.Id)
                .ToArrayAsync(stoppingToken);
        }

        private async Task ProcessBookingAsync(Guid bookingId, CancellationToken stoppingToken)
        {
            await Task.Delay(PollingInterval, stoppingToken);

            try
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                IBookingService bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                await bookingService.ConfirmAsync(bookingId, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Ошибка обработки бронирования {BookingId}", bookingId);

                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                IBookingService bookingService = scope.ServiceProvider.GetRequiredService<IBookingService>();
                await bookingService.RejectAsync(bookingId, stoppingToken);
            }
        }
    }
}

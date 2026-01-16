using Microsoft.EntityFrameworkCore;
using Reportly.Persistance;
using Reportly.Services;

namespace Reportly.BackgroundJobs;

public class ExtendSubscriptionJob : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;

    public ExtendSubscriptionJob(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ResetReportCountAsync(stoppingToken);

                await ExtendSubscriptionAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                //ignore for now
            }

            var delay = TimeSpan.FromHours(24);
                        
            await Task.Delay(delay, stoppingToken);           
        }
    }

    private async Task ResetReportCountAsync(CancellationToken stoppingToken)
    {
        //reset each first of the month
        if (DateTime.UtcNow.Day != 1)
            return;

        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReportlyDbContext>();

            var users = await context.ApplicationUsers
                .Where(x => !x.IsTrial && x.ReportCount > 0 && x.ValidUntil > DateTime.UtcNow)
                .ToListAsync(stoppingToken);

            foreach (var user in users)
            {
                user.ReportCount = 0;                
            }

            await context.SaveChangesAsync();
        }
    }

    private async Task ExtendSubscriptionAsync(CancellationToken stoppingToken)
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<ReportlyDbContext>();
            var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();

            //gets user that are expected to expire in +/- 3 days
            var users = await context.ApplicationUsers
                .Where(x => !x.IsTrial && x.ValidUntil >= DateTime.UtcNow.AddDays(-3) && x.ValidUntil <= DateTime.UtcNow.AddDays(3))
                .ToListAsync(stoppingToken);

            var payments = await context.Payments
                .Where(x => x.IsActive && users.Select(y => y.UserId).Contains(x.UserId))
                .ToListAsync(stoppingToken);

            foreach (var user in users)
            {
                var subscriptionId = payments.FirstOrDefault(x => x.UserId == user.UserId)?.SubscriptionId;

                if (subscriptionId == null)
                    continue;

                var paymentDetails = await paymentService.GetSubscriptionDetailsAsync(subscriptionId);

                if (paymentDetails.Status == "SUSPENDED" || paymentDetails.Status == "CANCELLED")
                {
                    user.PaymentFailed = true;
                }
                else
                {
                    user.PaymentFailed = false;
                }

                if (user.ValidUntil <= paymentDetails.LastPaymentTime)
                {
                    user.ValidUntil = paymentDetails.NextBillingTime;
                    user.RenewedAt = DateTime.UtcNow;
                    user.PaymentFailed = false;
                }
            }

            await context.SaveChangesAsync();
        }
    }
}

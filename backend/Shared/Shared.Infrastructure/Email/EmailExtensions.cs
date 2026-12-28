using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Infrastructure.Email;

public static class EmailExtensions
{
    // Called once, by Host.Api. A module only takes EmailQueue in a constructor.
    public static IServiceCollection AddEmailSending(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        services.AddOptions<EmailOptions>()
            .Bind(section)
            .Validate(options => options.QueueCapacity > 0 && options.MaxAttempts > 0,
                "Email: QueueCapacity and MaxAttempts must be positive.")
            .Validate(options => options.AttemptTimeout > TimeSpan.Zero && options.RetryDelay >= TimeSpan.Zero,
                "Email: AttemptTimeout must be positive and RetryDelay must not be negative.")
            .Validate(options => options.Delivery != EmailDelivery.Folder || options.FolderPath.Length > 0,
                "Email: FolderPath must be set when Delivery is Folder.")
            .Validate(options => options.Delivery != EmailDelivery.Smtp
                    || (options.Smtp.Host.Length > 0 && options.Smtp.Sender.Length > 0),
                "Email: Smtp:Host and Smtp:Sender must be set when Delivery is Smtp.")
            .ValidateOnStart();

        if (section.GetValue("Delivery", EmailDelivery.Smtp) == EmailDelivery.Folder)
        {
            services.AddSingleton<IEmailSender, FolderEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        services.AddSingleton<EmailQueue>();
        services.AddHostedService<EmailSendingService>();
        return services;
    }
}

using System.Text;
using System.Text.Json.Serialization;
using Administration.Api;
using Administration.Infrastructure;
using Chats.Api;
using Chats.Infrastructure;
using Exploration.Api;
using Exploration.Infrastructure;
using Games.Api;
using Games.Infrastructure;
using Host.Api;
using Identity.Api;
using Identity.Infrastructure;
using Maps.Api;
using Maps.Infrastructure;
using Media.Api;
using Media.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Notifications.Api;
using Notifications.Infrastructure;
using Notifications.Infrastructure.Delivery;
using Payment.Api;
using Payment.Infrastructure;
using Recommendations.Infrastructure;
using Scalar.AspNetCore;
using Shared.Infrastructure.Email;
using Social.Api;
using Social.Infrastructure;
using Weather.Infrastructure;

const string NotificationsHubPath = "/hubs/notifications";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddIdentityControllers()
    .AddMediaControllers()
    .AddMapsControllers()
    .AddNotificationsControllers()
    .AddChatsControllers()
    .AddAdministrationControllers()
    .AddExplorationControllers()
    .AddGamesControllers()
    .AddSocialControllers()
    .AddPaymentControllers();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            // The default accepts a token for 5 more minutes; this server both issues and checks it.
            ClockSkew = TimeSpan.Zero
        };
        // A WebSocket carries no Authorization header, so the SignalR client sends the token
        // as access_token in the address. It is read only for the hub, never for the API.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) && context.Request.Path.StartsWithSegments(NotificationsHubPath))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks().AddCheck<ExternalServicesHealthCheck>("external-services");

builder.Services.AddEmailSending(builder.Configuration);

builder.Services
    .AddIdentityModule(builder.Configuration)
    .AddMediaModule(builder.Configuration)
    .AddMapsModule(builder.Configuration)
    .AddWeatherModule(builder.Configuration)
    .AddNotificationsModule(builder.Configuration)
    .AddChatsModule(builder.Configuration)
    .AddAdministrationModule(builder.Configuration)
    .AddExplorationModule(builder.Configuration)
    .AddGamesModule(builder.Configuration)
    .AddSocialModule(builder.Configuration)
    .AddPaymentModule(builder.Configuration)
    // Last: its background job reads other modules, and hosted services start in this order.
    .AddRecommendationsModule(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>(NotificationsHubPath);
// Anonymous: it shows only whether each external service can be used, never a key or user data.
app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = HealthReportWriter.WriteAsync })
    .AllowAnonymous();

app.Run();

public partial class Program;

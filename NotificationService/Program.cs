using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Events;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName!));
    options.UseSnakeCaseNamingConvention();
});

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddSingleton<ISmtpEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<INotificationJobService, NotificationJobService>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<RegistrationCreatedConsumer>();
    x.AddConsumer<RegistrationStatusChangedConsumer>();
    x.AddConsumer<ReminderDueConsumer>();
    x.AddConsumer<RewardRequestCreatedConsumer>();
    x.AddConsumer<RewardRequestStatusChangedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var host = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
        var port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672");
        var username = builder.Configuration["RabbitMQ:Username"] ?? "guest";
        var password = builder.Configuration["RabbitMQ:Password"] ?? "guest";
        var vhost = builder.Configuration["RabbitMQ:VirtualHost"] ?? "/";

        cfg.Host($"rabbitmq://{username}:{password}@{host}:{port}/{vhost}");

        cfg.ReceiveEndpoint("registration-created", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<RegistrationCreatedConsumer>(context);
        });
        cfg.ReceiveEndpoint("registration-status-changed", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<RegistrationStatusChangedConsumer>(context);
        });
        cfg.ReceiveEndpoint("reminder-due", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<ReminderDueConsumer>(context);
        });
        cfg.ReceiveEndpoint("reward-request-created", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<RewardRequestCreatedConsumer>(context);
        });
        cfg.ReceiveEndpoint("reward-request-status-changed", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<RewardRequestStatusChangedConsumer>(context);
        });
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();

public partial class Program
{
}

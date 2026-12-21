using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using NotificationService.Data;
using NotificationService.Events;
using NotificationService.Services;
using NotificationService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

var rabbitHost = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
var rabbitPort = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672");
var rabbitUsername = builder.Configuration["RabbitMQ:Username"] ?? "guest";
var rabbitPassword = builder.Configuration["RabbitMQ:Password"] ?? "guest";
var rabbitVhost = builder.Configuration["RabbitMQ:VirtualHost"] ?? "/";
var userShortAddress = new Uri($"rabbitmq://{rabbitHost}:{rabbitPort}/{rabbitVhost}/user-short");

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
    x.AddRequestClient<UserShortRequest>(userShortAddress);

    x.AddConsumer<RegistrationCreatedConsumer>();
    x.AddConsumer<RegistrationStatusChangedConsumer>();
    x.AddConsumer<RewardRequestCreatedConsumer>();
    x.AddConsumer<RewardRequestStatusChangedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host($"rabbitmq://{rabbitUsername}:{rabbitPassword}@{rabbitHost}:{rabbitPort}/{rabbitVhost}");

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

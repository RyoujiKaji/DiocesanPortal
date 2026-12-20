using MassTransit;
using Microsoft.EntityFrameworkCore;
using VolunteerService.Data;
using VolunteerService.Events;
using VolunteerService.Repositories;
using VolunteerService.Repositories.Interfaces;
using VolunteerService.Services;
using VolunteerService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName!));
    options.UseSnakeCaseNamingConvention();
});

builder.Services.AddScoped<IVolunteerProfileRepository, VolunteerProfileRepository>();
builder.Services.AddScoped<IRewardRepository, RewardRepository>();
builder.Services.AddScoped<IRewardRequestRepository, RewardRequestRepository>();
    builder.Services.AddScoped<IUserProjectionRepository, UserProjectionRepository>();
    builder.Services.AddScoped<IHourTransactionRepository, HourTransactionRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IVolunteerService, global::VolunteerService.Services.VolunteerService>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<UserChangedConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var host = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
        var port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672");
        var username = builder.Configuration["RabbitMQ:Username"] ?? "guest";
        var password = builder.Configuration["RabbitMQ:Password"] ?? "guest";
        var vhost = builder.Configuration["RabbitMQ:VirtualHost"] ?? "/";

        cfg.Host($"rabbitmq://{username}:{password}@{host}:{port}/{vhost}");

        cfg.ReceiveEndpoint("volunteer-user-projection", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<UserChangedConsumer>(context);
        });
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition =
            System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Encoder =
            System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        options.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter(
                System.Text.Json.JsonNamingPolicy.CamelCase));
    });

var app = builder.Build();

app.UseHttpsRedirection();

app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();

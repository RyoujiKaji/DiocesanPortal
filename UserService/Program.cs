using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using UserService.Data;
using UserService.Data.Repositories;
using UserService.Events;
using UserService.Repositories.Interfaces;
using UserService.Services;
using UserService.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Настройка сериализации ответов и запросов
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Не включаем в JSON свойства со значением null
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
        // Оставляем кириллицу читаемой без экранирования в \uXXXX
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        // enum как строки в нижнем регистре через подчеркивание
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(
            System.Text.Json.JsonNamingPolicy.SnakeCaseLower));
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Регистрируем бд
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    // Подключаем Npgsql и явно указываем сборку, где лежат миграции
    options.UseNpgsql(connectionString, npgsqlOptions =>
        npgsqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName!));
    // переводим имена таблиц и атрибутов в snake_case
    options.UseSnakeCaseNamingConvention();
});

// Репозитории и сервисы
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRefreshSessionRepository, RefreshSessionRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
builder.Services.AddScoped<IUserSeeder, UserSeeder>();
builder.Services.AddScoped<IAuthService, AuthService>();
// global:: нужен, чтобы имя класса UserService не конфликтовало с корневым namespace UserService
builder.Services.AddScoped<IUserService, global::UserService.Services.UserService>();
builder.Services.AddScoped<JwtTokenGenerator>();

// при старте загружаем приватный ключ для подписи токенов
var jwtKeyProvider = new JwtKeyProvider(builder.Configuration);
var rsaSigningKey = jwtKeyProvider.SigningKey;
builder.Services.AddSingleton(jwtKeyProvider);
builder.Services.AddSingleton<RsaSecurityKey>(rsaSigningKey);

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// Подключаем MassTransit и RabbitMQ 
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<UserShortRequestConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        var host = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
        var port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672");
        var username = builder.Configuration["RabbitMQ:Username"] ?? "guest";
        var password = builder.Configuration["RabbitMQ:Password"] ?? "guest";
        var vhost = builder.Configuration["RabbitMQ:VirtualHost"] ?? "/";

        cfg.Host($"rabbitmq://{username}:{password}@{host}:{port}/{vhost}");

        cfg.ReceiveEndpoint("user-short", e =>
        {
            e.PrefetchCount = 1;
            e.UseMessageRetry(r => r.Interval(2, TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<UserShortRequestConsumer>(context);
        });
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "User Service API");
    });
}

app.MapControllers();

//применяем миграции и сид
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<IUserSeeder>();
    await seeder.SeedAsync();
}

app.Run();

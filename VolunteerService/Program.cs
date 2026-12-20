using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using VolunteerService.Common;
using VolunteerService.Contracts.Responses;
using VolunteerService.Data;
using VolunteerService.Data.Repositories;
using VolunteerService.Events;
using VolunteerService.Services;

// Keep raw JWT claim types ("sub", "role", "email", "name") instead of mapping
// them to ClaimTypes.* so controllers can read them directly (matches the plan
// and the Gateway which reads "sub"/"role" first).
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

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

var jwtKeyProvider = new JwtKeyProvider(builder.Configuration);
var rsaValidationKey = jwtKeyProvider.ValidationKey;
builder.Services.AddSingleton(jwtKeyProvider);
builder.Services.AddSingleton<RsaSecurityKey>(rsaValidationKey);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "user-service",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "diocesan-portal",
            IssuerSigningKey = rsaValidationKey,
        };
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = c =>
            {
                Console.WriteLine($"[AUTH FAIL] {c.Exception.GetType().Name}: {c.Exception.Message}");
                return Task.CompletedTask;
            },
            OnTokenValidated = c =>
            {
                Console.WriteLine("[TOKEN VALIDATED] sub=" + c.Principal.FindFirst("sub")?.Value ?? "nameid=" + c.Principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
                return Task.CompletedTask;
            }
        };
    });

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

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
        var ex = exceptionHandlerPathFeature?.Error;
        if (ex is AppException appEx)
        {
            context.Response.StatusCode = appEx.StatusCode;
            context.Response.ContentType = "application/json";
            var body = System.Text.Json.JsonSerializer.Serialize(new { code = appEx.Code, message = appEx.Message });
            await context.Response.WriteAsync(body);
            return;
        }
        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";
        var body500 = System.Text.Json.JsonSerializer.Serialize(new { code = "INTERNAL_ERROR", message = ex?.Message ?? "Internal server error" });
        await context.Response.WriteAsync(body500);
    });
});

app.UseAuthentication();
app.UseAuthorization();

// Populate X-User-Id and X-Role headers from validated JWT claims
app.Use(async (context, next) =>
{
    if (context.User?.Identity?.IsAuthenticated == true)
    {
        var sub = context.User.FindFirst("sub")?.Value
            ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var role = context.User.FindFirst("role")?.Value
            ?? context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (!string.IsNullOrEmpty(sub))
            context.Request.Headers["X-User-Id"] = sub;
        if (!string.IsNullOrEmpty(role))
            context.Request.Headers["X-Role"] = role;
    }
    await next();
});

app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.Run();

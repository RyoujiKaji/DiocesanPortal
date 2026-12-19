using Gateway.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("ocelot.json", 
    optional: false,  //файл обязателен
    reloadOnChange: false); // считать 1 раз и не следить за изменениями

builder.Services.AddOcelot();

// Создаем объект ключа
var rsaValidationKey = new JwtKeyProvider(builder.Configuration).ValidationKey;
builder.Services.AddSingleton<RsaSecurityKey>(rsaValidationKey);

// Настраиваем проверку токена
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtIssuer = jwtSection["Issuer"] ?? "user-service";
var jwtAudience = jwtSection["Audience"] ?? "diocesan-portal";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = rsaValidationKey
        };
        options.MapInboundClaims = false;
    });

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

await app.UseOcelot();

app.Run();

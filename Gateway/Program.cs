using Gateway.Middleware;
using Gateway.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Load Ocelot configuration from ocelot.json
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: false);

builder.Services.AddControllers();
builder.Services.AddOcelot();

// Register RSA validation key provider as Singleton
var jwtKeyProvider = new JwtKeyProvider(builder.Configuration);
var rsaValidationKey = jwtKeyProvider.ValidationKey;
builder.Services.AddSingleton(jwtKeyProvider);
builder.Services.AddSingleton<RsaSecurityKey>(rsaValidationKey);

// Configure JWT settings from configuration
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
            IssuerSigningKey = rsaValidationKey,
        };
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();

// JwtHeadersMiddleware validates JWT and injects X-User-Id / X-Role headers.
// Must run BEFORE UseOcelot to strip client headers and inject trusted ones.
app.UseMiddleware<JwtHeadersMiddleware>(jwtIssuer, jwtAudience);

app.UseAuthorization();

// Ocelot must run BEFORE MapControllers to handle proxy routes before endpoint routing returns 404.
await app.UseOcelot();

app.MapControllers();

app.Run();

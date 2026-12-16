using Gateway.Middleware;
using Gateway.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Register RSA validation key provider as Singleton
var jwtKeyProvider = new Gateway.Services.JwtKeyProvider(builder.Configuration);
var rsaValidationKey = jwtKeyProvider.ValidationKey;
builder.Services.AddSingleton(jwtKeyProvider);
builder.Services.AddSingleton<RsaSecurityKey>(rsaValidationKey);

// Configure JWT settings from configuration
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtIssuer = jwtSection["Issuer"] ?? "user-service";
var jwtAudience = jwtSection["Audience"] ?? "diocesan-portal";

// Add JWT Bearer authentication for token validation in middleware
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

// JwtHeadersMiddleware validates JWT and injects X-User-Id / X-Role headers
app.UseMiddleware<JwtHeadersMiddleware>(jwtIssuer, jwtAudience);

app.UseAuthorization();

// ProxyMiddleware forwards requests to the UserService
app.UseMiddleware<ProxyMiddleware>();

app.MapControllers();

app.Run();

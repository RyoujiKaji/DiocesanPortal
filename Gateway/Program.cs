using Gateway.Middleware;
using Gateway.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add Ocelot configuration from ocelot.json
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOcelot();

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

// JwtHeadersMiddleware must run BEFORE UseOcelot to strip client headers and inject trusted ones
app.UseMiddleware<JwtHeadersMiddleware>();

app.UseAuthorization();

app.MapControllers();

await app.UseOcelot();

app.Run();

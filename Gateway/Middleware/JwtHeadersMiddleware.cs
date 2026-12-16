using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;

namespace Gateway.Middleware
{
    public class JwtHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly RsaSecurityKey _validationKey;
        private readonly string _issuer;
        private readonly string _audience;

        private static readonly string[] AnonymousRoutes =
        {
            "/api/v1/auth/register",
            "/api/v1/auth/login",
            "/api/v1/auth/refresh",
            "/api/v1/auth/logout",
        };

        public JwtHeadersMiddleware(
            RequestDelegate next,
            RsaSecurityKey validationKey,
            string issuer,
            string audience)
        {
            _next = next;
            _validationKey = validationKey;
            _issuer = issuer;
            _audience = audience;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var method = context.Request.Method;

            Console.WriteLine($"[JWT] InvokeAsync: {method} {path}");

            // Always strip client-supplied X-User-Id and X-Role to prevent spoofing
            context.Request.Headers.Remove("X-User-Id");
            context.Request.Headers.Remove("X-Role");

            // Add X-Correlation-Id if missing
            if (!context.Request.Headers.ContainsKey("X-Correlation-Id"))
            {
                context.Request.Headers["X-Correlation-Id"] = Guid.NewGuid().ToString();
            }

            // Anonymous routes - skip token validation entirely
            if (IsAnonymousRoute(path, method))
            {
                await _next(context);
                return;
            }

            // Protected routes - require valid Bearer token
            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsync("{\"type\":\"https://tools.ietf.org/html/rfc9110#section-15.5.2\",\"title\":\"Unauthorized\",\"status\":401,\"detail\":\"Missing or invalid Authorization header\",\"code\":\"UNAUTHORIZED\"}");
                return;
            }

            var token = authHeader.Substring("Bearer ".Length).Trim();

            Console.WriteLine($"[JWT] Validating token for path={path}, issuer={_issuer}, audience={_audience}");

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _issuer,
                    ValidAudience = _audience,
                    IssuerSigningKey = _validationKey,
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out _);

                var subClaim = principal.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier);
                var roleClaim = principal.Claims.FirstOrDefault(c => c.Type == "role" || c.Type == System.Security.Claims.ClaimTypes.Role);

                Console.WriteLine($"[JWT] Token validated. subClaim={subClaim?.Value ?? "null"}, roleClaim={roleClaim?.Value ?? "null"}");
                Console.WriteLine($"[JWT] All claims: {string.Join(", ", principal.Claims.Select(c => $"{c.Type}={c.Value}"))}");

                if (subClaim != null)
                {
                    context.Request.Headers["X-User-Id"] = subClaim.Value;
                }

                if (roleClaim != null)
                {
                    context.Request.Headers["X-Role"] = roleClaim.Value;
                }

                await _next(context);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[JWT] Token validation failed: {ex.Message}");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsync("{\"type\":\"https://tools.ietf.org/html/rfc9110#section-15.5.2\",\"title\":\"Unauthorized\",\"status\":401,\"detail\":\"Invalid or expired token\",\"code\":\"INVALID_TOKEN\"}");
            }
        }

        private static bool IsAnonymousRoute(string path, string method)
        {
            // Exact matches for auth routes (POST only for register/login/refresh/logout)
            if (AnonymousRoutes.Contains(path) && method.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // GET /api/v1/public/... is always anonymous
            if (method.Equals("GET", StringComparison.OrdinalIgnoreCase) &&
                path.StartsWith("/api/v1/public/", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }
    }
}

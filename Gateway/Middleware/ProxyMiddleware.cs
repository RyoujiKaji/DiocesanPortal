using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Gateway.Middleware
{
    public class ProxyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Dictionary<string, string> _routeMap;

        public ProxyMiddleware(
            RequestDelegate next,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _next = next;
            _httpClientFactory = httpClientFactory;

            // Docker internal network hostnames and internal container ports
            // All services listen on internal port 8080
            _routeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                // UserService: auth + users
                { "/api/v1/auth", "http://userservice:8080" },
                { "/api/v1/users", "http://userservice:8080" },
                // EventService
                { "/api/v1/events", "http://eventservice:8080" },
                // VolunteerService
                { "/api/v1/volunteers", "http://volunteerservice:8080" },
                // NotificationService
                { "/api/v1/notifications", "http://notificationservice:8080" },
            };
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            // Find the matching route prefix and resolve downstream base URL
            string? downstreamBaseUrl = null;
            string matchedPrefix = string.Empty;

            foreach (var (prefix, baseUrl) in _routeMap)
            {
                if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    downstreamBaseUrl = baseUrl;
                    matchedPrefix = prefix;
                    break;
                }
            }

            if (downstreamBaseUrl == null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsync($"No downstream route configured for path: {path}");
                return;
            }

            // Strip /api/v1 from the path, keep the rest (e.g. /api/v1/auth/login -> /auth/login)
            var apiPrefix = "/api/v1";
            var downstreamPath = path;
            if (path.StartsWith(apiPrefix, StringComparison.OrdinalIgnoreCase))
            {
                downstreamPath = path.Substring(apiPrefix.Length);
            }
            if (!downstreamPath.StartsWith("/"))
            {
                downstreamPath = "/" + downstreamPath;
            }

            var downstreamUrl = downstreamBaseUrl + downstreamPath + context.Request.QueryString.Value;

            var client = _httpClientFactory.CreateClient();
            var downstreamRequest = new HttpRequestMessage
            {
                Method = new HttpMethod(context.Request.Method),
                RequestUri = new Uri(downstreamUrl)
            };

            // Copy request headers (excluding hop-by-hop and Host)
            var excludedHeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "host", "connection", "transfer-encoding", "content-length"
            };

            Console.WriteLine($"[PROXY] {context.Request.Method} {path} -> {downstreamUrl}");

            foreach (var header in context.Request.Headers)
            {
                if (!excludedHeaders.Contains(header.Key))
                {
                    downstreamRequest.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
                }
            }

            // Copy request body for methods that have one
            if (context.Request.Method.Equals("POST", StringComparison.OrdinalIgnoreCase) ||
                context.Request.Method.Equals("PUT", StringComparison.OrdinalIgnoreCase) ||
                context.Request.Method.Equals("PATCH", StringComparison.OrdinalIgnoreCase) ||
                context.Request.Method.Equals("DELETE", StringComparison.OrdinalIgnoreCase))
            {
                context.Request.EnableBuffering();
                using var ms = new MemoryStream();
                await context.Request.Body.CopyToAsync(ms);
                var bodyBytes = ms.ToArray();
                context.Request.Body.Position = 0;

                if (bodyBytes.Length > 0)
                {
                    downstreamRequest.Content = new ByteArrayContent(bodyBytes);
                    if (!string.IsNullOrEmpty(context.Request.ContentType))
                    {
                        downstreamRequest.Content.Headers.ContentType =
                            new System.Net.Http.Headers.MediaTypeHeaderValue(context.Request.ContentType);
                    }
                }
            }

            var downstreamResponse = await client.SendAsync(downstreamRequest, context.RequestAborted);

            context.Response.StatusCode = (int)downstreamResponse.StatusCode;

            // Copy response headers
            foreach (var header in downstreamResponse.Headers)
            {
                if (!excludedHeaders.Contains(header.Key))
                {
                    context.Response.Headers[header.Key] = header.Value.ToArray();
                }
            }

            // Copy content headers
            if (downstreamResponse.Content != null)
            {
                foreach (var header in downstreamResponse.Content.Headers)
                {
                    if (!excludedHeaders.Contains(header.Key))
                    {
                        context.Response.Headers[header.Key] = header.Value.ToArray();
                    }
                }

                await downstreamResponse.Content.CopyToAsync(context.Response.Body);
            }
        }
    }
}

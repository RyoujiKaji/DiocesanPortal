using Microsoft.AspNetCore.Mvc;

namespace EventService.Common
{
    public static class EventProblemDetailsFactory
    {
        public static ProblemDetails Create(int statusCode, string title, string detail, string code)
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
            };
            problem.Extensions["code"] = code;
            return problem;
        }

        public static ProblemDetails Validation(string detail) =>
            Create(400, "Validation Error", detail, "VALIDATION_ERROR");

        public static ProblemDetails Unauthenticated() =>
            Create(401, "Unauthorized", "User is not authenticated", "UNAUTHENTICATED");

        public static ProblemDetails Forbidden() =>
            Create(403, "Forbidden", "Access denied", "FORBIDDEN");

        public static ProblemDetails EventNotFound() =>
            Create(404, "Not found", "Event not found", "EVENT_NOT_FOUND");

        public static ProblemDetails FromAppException(AppException exception) =>
            Create(exception.StatusCode, TitleFor(exception.StatusCode), exception.Message, exception.Code);

        private static string TitleFor(int statusCode) => statusCode switch
        {
            400 => "Validation Error",
            401 => "Unauthorized",
            403 => "Forbidden",
            404 => "Not found",
            409 => "Conflict",
            _ => "Error"
        };
    }
}
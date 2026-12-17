namespace VolunteerService.Common
{
    using Microsoft.AspNetCore.Mvc;

    public static class ProblemDetailsFactory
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

        public static ProblemDetails ValidationError(string detail) =>
            Create(400, "Validation Error", detail, "VALIDATION_ERROR");

        public static ProblemDetails NotFound(string detail) =>
            Create(404, "Not found", detail, "NOT_FOUND");

        public static ProblemDetails Forbidden() =>
            Create(403, "Forbidden", "Access denied", "FORBIDDEN");

        public static ProblemDetails Conflict(string code, string detail) =>
            Create(409, "Conflict", detail, code);
    }
}

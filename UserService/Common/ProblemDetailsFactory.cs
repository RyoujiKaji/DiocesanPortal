using Microsoft.AspNetCore.Mvc;

namespace UserService.Common
{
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

        public static ProblemDetails EmailAlreadyExists() =>
            Create(409, "Email already exists", "A user with this email already exists", "EMAIL_ALREADY_EXISTS");

        public static ProblemDetails ProfileDeleted() =>
            Create(409, "Profile deleted", "The user profile is deleted", "PROFILE_DELETED");

        public static ProblemDetails InvalidCredentials() =>
            Create(401, "Invalid credentials", "Invalid email or password", "INVALID_CREDENTIALS");

        public static ProblemDetails UserArchived() =>
            Create(403, "User archived", "The user account is archived", "USER_ARCHIVED");

        public static ProblemDetails Forbidden() =>
            Create(403, "Forbidden", "Access denied", "FORBIDDEN");

        public static ProblemDetails NotFound(string detail) =>
            Create(404, "Not found", detail, "NOT_FOUND");
    }
}

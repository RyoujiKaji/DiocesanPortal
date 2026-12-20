using Microsoft.AspNetCore.Mvc;
using VolunteerService.Common;

namespace VolunteerService.Common
{
    public static class ControllerExtensions
    {
        public static ObjectResult MakeProblem(this ControllerBase controller, int statusCode, string code, string detail)
        {
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = code,
                Detail = detail,
            };
            problem.Extensions["code"] = code;
            return new ObjectResult(problem) { StatusCode = statusCode };
        }

        public static ObjectResult Unauthenticated(this ControllerBase controller) =>
            controller.MakeProblem(401, "UNAUTHENTICATED", "User is not authenticated");

        public static ObjectResult ForbiddenResult(this ControllerBase controller) =>
            controller.MakeProblem(403, "FORBIDDEN", "Access denied");

        public static ObjectResult ProblemFromAppException(this ControllerBase controller, AppException ex) =>
            controller.MakeProblem(ex.StatusCode, ex.Code, ex.Message);
    }
}

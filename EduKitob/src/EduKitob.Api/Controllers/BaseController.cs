using System.Security.Claims;
using EduKitob.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace EduKitob.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    protected Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

    protected IActionResult ToResponse<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return result.StatusCode == 201 ? StatusCode(201, result.Data) : Ok(result.Data);

        return result.StatusCode switch
        {
            401 => Unauthorized(new { error = result.Error }),
            403 => Forbid(),
            404 => NotFound(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error })
        };
    }
}

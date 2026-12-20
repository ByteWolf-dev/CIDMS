using Dms.Core.Data;
using Dms.Web.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Dms.Web.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    IAntiforgery antiforgery,
    IValidator<LoginRequest> loginValidator) : ControllerBase
{
    /// <summary>Writes the XSRF-TOKEN cookie. Call it at start and again after login and logout.</summary>
    [AllowAnonymous]
    [HttpGet("antiforgery")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult GetAntiforgeryToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false, // Angular has to read this one
            Secure = true,
            SameSite = SameSiteMode.Strict
        });
        return NoContent();
    }

    /// <summary>Checks the password and sets the session cookie.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.FindByEmailAsync(request.Email);
        var succeeded = user is not null && (await signIn.PasswordSignInAsync(
            user, request.Password, isPersistent: false, lockoutOnFailure: true)).Succeeded;

        return succeeded
            ? await CreateResponseAsync(user!)
            : Problem("Email or password is incorrect.", statusCode: StatusCodes.Status401Unauthorized);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    /// <summary>Returns the signed-in user, or 401.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> GetCurrentUser()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Unauthorized() : await CreateResponseAsync(user);
    }

    private async Task<CurrentUserResponse> CreateResponseAsync(ApplicationUser user) =>
        new(user.Id, user.Email!, user.DisplayName, await users.GetRolesAsync(user));
}

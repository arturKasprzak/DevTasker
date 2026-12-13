
using System.ComponentModel.DataAnnotations;

using DevTasker.Application;
using Microsoft.AspNetCore.Mvc;

namespace DevTasker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var userDto = await _authService.RegisterAsync(request.Email, request.Name, request.Password);

        return Created(string.Empty, userDto);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.Email, request.Password);

        return Ok(result);
    }

    public record LoginRequest([Required] string Email, [Required] string Password);
    public record RegisterRequest([Required] string Name, [Required] string Email, [Required] string Password);
}

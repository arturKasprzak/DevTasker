
using System.Security.Authentication;

using DevTasker.Domain;

using Microsoft.AspNetCore.Identity;

namespace DevTasker.Application;
public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthService(IUserRepository userRepository, ITokenService tokenService, IPasswordHasher<User> passwordHasher)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
    }

    public async Task<AuthResponse> LoginAsync(string email, string password)
    {
        var user = await _userRepository.GetByEmailAsync(email);

        if(user is null)
        {
            throw new InvalidCredentialsException();
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        if(result == PasswordVerificationResult.Failed)
        {
            throw new InvalidCredentialsException();
        }

        var token = _tokenService.GenerateToken(user);

        return new AuthResponse(token, DateTime.UtcNow.AddHours(1));
    }

    public async Task<UserDto> RegisterAsync(string email, string name, string password)
    {
        if(await _userRepository.GetByEmailAsync(email) is not null)
        {
            throw new EmailAlreadyExistsException(email);
        }

        var user = new User(email, name, "placeholder");
        var passwordHash = _passwordHasher.HashPassword(user, password);
        user.SetPasswordHash(passwordHash);
        await _userRepository.AddAsync(user);
        return new UserDto(user.Id, user.Name, user.Email);
    }
}

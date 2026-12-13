namespace DevTasker.Application;

public interface IAuthService
{
    Task<UserDto> RegisterAsync(string email, string name, string password);
    Task<AuthResponse> LoginAsync(string email, string password);
}

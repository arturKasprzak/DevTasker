using DevTasker.Domain;

namespace DevTasker.Application;
public interface ITokenService
{    
    string GenerateToken(User user);
}

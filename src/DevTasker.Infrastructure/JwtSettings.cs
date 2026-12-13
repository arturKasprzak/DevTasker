namespace DevTasker.Infrastructure;
public class JwtSettings
{
    public string Secret { get; set; }
    public string Issuer { get; set; }
    public string Audience { get; set; }
    public int ExpiresInHours { get; set; }
}

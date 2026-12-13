namespace DevTasker.Application;
public class EmailAlreadyExistsException : Exception
{
    public EmailAlreadyExistsException(string email) : base($"User with email: {email} exsist")
    {
        
    }
}

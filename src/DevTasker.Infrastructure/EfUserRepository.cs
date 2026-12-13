using DevTasker.Application;
using DevTasker.Domain;

using Microsoft.EntityFrameworkCore;

namespace DevTasker.Infrastructure;

public class EfUserRepository : IUserRepository
{
    private readonly DevTaskerDbContext _devTaskerDbContext;

    public EfUserRepository(DevTaskerDbContext devTaskerDbContext)
    {
        _devTaskerDbContext = devTaskerDbContext;
    }

    public async Task AddAsync(User user)
    {
        await _devTaskerDbContext.Users.AddAsync(user);
        await _devTaskerDbContext.SaveChangesAsync();
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        return _devTaskerDbContext.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public Task<User?> GetByIdAsync(Guid id)
    {
        return _devTaskerDbContext.Users.FindAsync(id).AsTask();
    }
}
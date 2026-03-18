using Microsoft.EntityFrameworkCore;
using LSC.AgenticUserPortal.Api.Entities;

namespace LSC.AgenticUserPortal.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly LscagenticUserPortalContext _context;

    public UserRepository(LscagenticUserPortalContext context)
    {
        _context = context;
    }

    public async Task<List<UserProfile>> GetAllAsync()
    {
        return await _context.UserProfiles
            .Where(x => !x.IsDeleted)
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .ToListAsync();
    }

    public Task<UserProfile?> GetByEmailAsync(string email) =>
    _context.UserProfiles
        .Where(x => !x.IsDeleted && x.Email == email)
        .FirstOrDefaultAsync();

    public async Task<UserProfile?> GetByIdAsync(int id)
    {
        return await _context.UserProfiles
            .Include(x => x.UserRoles)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
    }

    public async Task<List<UserProfile>> SearchByNameAsync(string name)
    {
        return await _context.UserProfiles
            .Where(x => !x.IsDeleted &&
                   (x.FirstName + " " + x.LastName).Contains(name))
            .ToListAsync();
    }

    public async Task AddAsync(UserProfile user)
    {
        await _context.UserProfiles.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(UserProfile user)
    {
        _context.UserProfiles.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task SoftDeleteAsync(UserProfile user)
    {
        user.IsDeleted = true;
        user.IsActive = false;
        await _context.SaveChangesAsync();
    }
}
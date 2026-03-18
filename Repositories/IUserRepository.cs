using LSC.AgenticUserPortal.Api.Entities;

namespace LSC.AgenticUserPortal.Api.Repositories
{
    public interface IUserRepository
    {
        Task<List<UserProfile>> GetAllAsync();
        Task<UserProfile?> GetByIdAsync(int id);
        Task<List<UserProfile>> SearchByNameAsync(string name);
        Task AddAsync(UserProfile user);
        Task UpdateAsync(UserProfile user);
        Task SoftDeleteAsync(UserProfile user);
        Task<UserProfile?> GetByEmailAsync(string email);
    }
}

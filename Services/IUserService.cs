using LSC.AgenticUserPortal.Api.Entities;

namespace LSC.AgenticUserPortal.Api.Services;

public interface IUserService
{
    Task<List<UserProfile>> GetAllAsync();
    Task<List<UserProfile>> SearchAsync(string name);
    Task<UserProfile?> GetByIdAsync(int id);
    Task<UserProfile> CreateAsync(string firstName, string lastName, string email);
    Task<bool> DeleteAsync(int id);
    Task<UserProfile?> GetByEmailAsync(string email);
}
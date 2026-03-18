using LSC.AgenticUserPortal.Api.Entities;
using LSC.AgenticUserPortal.Api.Repositories;

namespace LSC.AgenticUserPortal.Api.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _repository;

    public UserService(IUserRepository repository)
    {
        _repository = repository;
    }

    public Task<List<UserProfile>> GetAllAsync()
        => _repository.GetAllAsync();

    public Task<List<UserProfile>> SearchAsync(string name)
        => _repository.SearchByNameAsync(name);

    public Task<UserProfile?> GetByIdAsync(int id)
        => _repository.GetByIdAsync(id);

    public async Task<UserProfile> CreateAsync(string firstName, string lastName, string email)
    {
        var user = new UserProfile
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        await _repository.AddAsync(user);
        return user;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _repository.GetByIdAsync(id);
        if (user == null) return false;

        await _repository.SoftDeleteAsync(user);
        return true;
    }

    public Task<UserProfile?> GetByEmailAsync(string email)
    {
        return _repository.GetByEmailAsync(email);
    }
}
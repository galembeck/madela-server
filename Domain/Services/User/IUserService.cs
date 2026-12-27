using Domain.Data.Models;
using Domain.Entities;
using Domain.Enumerator;
using Domain.SearchParameter;
using System.Linq.Expressions;

namespace Domain.Services;

public sealed record NewUser(string Name, string Email, UserRole Role, string Password);

public interface IUserService
{
    Task<User> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<PagedResult<T>> GetPagedAsync<T>(BaseSearchParameter search, Expression<Func<User, T>> select,
        Expression<Func<User, bool>>? filter = null, CancellationToken ct = default);
    Task<User> CreateAsync(NewUser input, CancellationToken ct = default);
    Task<User> UpdateProfileAsync(Guid id, string name, UserRole role, bool isActive, Guid? actorId, CancellationToken ct = default);
}

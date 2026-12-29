using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(AppDbContext context) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
}

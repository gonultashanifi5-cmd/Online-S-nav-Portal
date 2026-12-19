using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnlineSinavPortali.Models;

namespace OnlineSinavPortali.Repositories;

public sealed class UserRepository(AppDbContext context) : GenericRepository<User>(context)
{
    public Task<User?> FindActiveAsync(int id) =>
        Query().SingleOrDefaultAsync(user => user.Id == id && user.IsActive);

    public Task<int> UpdatePasswordAsync(User user, string newPasswordHash) =>
        CurrentAccount(user)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.PasswordHash, newPasswordHash));

    public Task<int> RecordLoginAsync(User user) =>
        CurrentAccount(user)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.LastLoginAtUtc, DateTimeOffset.UtcNow));

    public async Task<bool> UpdateAccessAsync(int administratorId, int memberId, string role, bool isActive, Guid? expectedVersion)
    {
        if (administratorId == memberId)
        {
            return false;
        }

        // Keep the acting administrator active until the other member's update commits.
        // This prevents two administrators from simultaneously removing each other's access.
        await using var transaction = await Context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (!await Query().AnyAsync(user => user.Id == administratorId && user.IsActive && user.Role == User.AdminRole))
            {
                return false;
            }

            var sessionVersion = Guid.NewGuid();
            var changed = await Query()
                .Where(user => user.Id == memberId && user.SessionVersion == expectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(user => user.Role, role)
                    .SetProperty(user => user.IsActive, isActive)
                    .SetProperty(user => user.SessionVersion, sessionVersion));

            await transaction.CommitAsync();
            return changed == 1;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            return false;
        }
    }

    private IQueryable<User> CurrentAccount(User user) =>
        Query().Where(item => item.Id == user.Id && item.IsActive && item.Role == user.Role &&
            item.PasswordHash == user.PasswordHash && item.SessionVersion == user.SessionVersion);
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Identity.Application;
using Conduit.Identity.Application.Queries.CurrentUser;
using Conduit.Identity.Application.Queries.Profile;
using Conduit.Identity.Domain.ValueObjects;
using Conduit.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using UserId = Conduit.Identity.Domain.UserId;

namespace Conduit.Identity.Infrastructure.Persistence;

public sealed class UsersReadRepository(IdentityDbContext dbContext) : IUsersReadRepository
{
    public async Task<Result<User>> GetByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var id = UserId.From(userId);
        var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return Error.NotFound("User.NotFound", "No user was found for the given id.");
        }

        return new User
        {
            Username = user.Username.Value,
            Email = user.Email.Value,
            Bio = user.Bio,
            Image = user.Image?.Value,
            Token = string.Empty,
        };
    }

    public async Task<Result<Profile>> GetProfileAsync(string username, Guid? viewerId, CancellationToken ct = default)
    {
        var usernameVo = Username.Rehydrate(username);
        var viewer = viewerId is { } value ? UserId.From(value) : (UserId?)null;

        var profile = await dbContext.Users.AsNoTracking()
            .Where(u => u.Username == usernameVo)
            .Select(u => new Profile
            {
                Username = u.Username.Value,
                Bio = u.Bio,
                Image = u.Image != null ? u.Image.Value : null,
                Following = viewer != null && dbContext.UserFollows.Any(f =>
                    f.FollowedUserId == u.Id && f.FollowerUserId == viewer),
            })
            .FirstOrDefaultAsync(ct);

        if (profile is null)
        {
            return Error.NotFound("User.NotFound", "No user was found for the given username.");
        }

        return profile;
    }

    public async Task<IReadOnlyDictionary<Guid, Profile>> GetProfilesAsync(IReadOnlyCollection<Guid> userIds, Guid? viewerId, CancellationToken ct = default)
    {
        var ids = userIds.Select(UserId.From).ToList();
        var viewer = viewerId is { } value ? UserId.From(value) : (UserId?)null;

        var rows = await dbContext.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                Profile = new Profile
                {
                    Username = u.Username.Value,
                    Bio = u.Bio,
                    Image = u.Image != null ? u.Image.Value : null,
                    Following = viewer != null && dbContext.UserFollows.Any(f =>
                        f.FollowedUserId == u.Id && f.FollowerUserId == viewer),
                },
            })
            .ToListAsync(ct);

        return rows.ToDictionary(row => row.Id.Value, row => row.Profile);
    }

    public async Task<IReadOnlyCollection<Guid>> GetFollowedUserIdsAsync(Guid followerId, CancellationToken ct = default)
    {
        var follower = UserId.From(followerId);

        var followed = await dbContext.UserFollows.AsNoTracking()
            .Where(f => f.FollowerUserId == follower)
            .Select(f => f.FollowedUserId)
            .ToListAsync(ct);

        return followed.ConvertAll(id => id.Value);
    }

    public async Task<Guid?> FindUserIdAsync(string username, CancellationToken ct = default)
    {
        var usernameVo = Username.Rehydrate(username);

        var id = await dbContext.Users.AsNoTracking()
            .Where(u => u.Username == usernameVo)
            .Select(u => (UserId?)u.Id)
            .FirstOrDefaultAsync(ct);

        return id?.Value;
    }
}

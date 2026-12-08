using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Domain.ValueObjects;

namespace Conduit.Articles.Application;

/// <summary>
/// Moves everything stored under one username - articles, comments and favorites - to another, in
/// one go and without loading the aggregates: a rename touches no rule of theirs, and a prolific
/// author can have thousands of rows. Articles keep their revision, so the rename neither collides
/// with a concurrent edit nor announces the article as edited.
/// </summary>
/// <remarks>
/// The module stores usernames, not user ids, so a rename can only be found by the previous name.
/// That is safe because Identity lets a user rename only once per lock period and keeps a given-up
/// name locked for that period: no second rename of the same user can overtake this one, and no
/// other user can own the previous name yet.
/// </remarks>
public interface IAuthorRenaming
{
    public Task RenameAsync(Username previousUsername, Username username, CancellationToken cancellationToken);
}

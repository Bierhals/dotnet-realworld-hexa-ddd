using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class AuthorRenaming(ArticlesDbContext context) : IAuthorRenaming
{
    public async Task RenameAsync(Username previousUsername, Username username, CancellationToken cancellationToken)
    {
        // Only this module's context is involved, so holding a transaction here does not block a
        // second connection the way it would in the article use cases - see IUnitOfWork.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.Articles
            .Where(article => article.Author == previousUsername)
            .ExecuteUpdateAsync(setters => setters.SetProperty(article => article.Author, username), cancellationToken);

        await context.Comments
            .Where(comment => comment.Author == previousUsername)
            .ExecuteUpdateAsync(setters => setters.SetProperty(comment => comment.Author, username), cancellationToken);

        await context.ArticleFavorites
            .Where(favorite => favorite.Username == previousUsername)
            .ExecuteUpdateAsync(setters => setters.SetProperty(favorite => favorite.Username, username), cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}

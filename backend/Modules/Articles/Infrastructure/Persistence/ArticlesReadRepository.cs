using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application;
using Conduit.Articles.Domain;
using Conduit.Articles.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Conduit.Articles.Infrastructure.Persistence;

public sealed class ArticlesReadRepository(ArticlesDbContext dbContext) : IArticlesReadRepository
{
    public async Task<ArticleProjection?> GetBySlugAsync(
        string slug,
        Guid? viewerId,
        CancellationToken cancellationToken = default)
    {
        var wantedSlug = ArticleSlug.Rehydrate(slug);

        var row = await Project(
                dbContext.Articles.AsNoTracking().Where(article => article.Slug == wantedSlug),
                viewerId)
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : ToProjection(row);
    }

    public async Task<ArticleProjectionPage> ListAsync(
        ArticleListFilter filter,
        Guid? viewerId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Articles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Tag))
        {
            var tagName = filter.Tag;
            query = query.Where(article => article.Tags.Any(tag => tag.Value == tagName));
        }

        if (filter.AuthorId is { } authorIdValue)
        {
            var authorId = UserId.From(authorIdValue);
            query = query.Where(article => article.AuthorId == authorId);
        }

        if (filter.FavoritedById is { } favoritedByIdValue)
        {
            var favoritedById = UserId.From(favoritedByIdValue);
            query = query.Where(article => dbContext.ArticleFavorites
                .Any(favorite => favorite.ArticleId == article.Id && favorite.UserId == favoritedById));
        }

        if (filter.AuthorIds is not null)
        {
            var authorIds = filter.AuthorIds.Select(UserId.From).ToList();
            query = query.Where(article => authorIds.Contains(article.AuthorId));
        }

        // Counted before paging, so the caller learns how many articles match the filter overall.
        var totalCount = await query.CountAsync(cancellationToken);

        // Ordering and paging happen on the articles themselves; projecting first would leave the
        // database sorting by a shape it cannot translate.
        var page = query
            .OrderByDescending(article => article.CreatedAtUtc)
            .Skip(filter.Offset)
            .Take(filter.Limit);

        var rows = await Project(page, viewerId).ToListAsync(cancellationToken);

        return new ArticleProjectionPage(rows.ConvertAll(ToProjection), totalCount);
    }

    public async Task<IReadOnlyCollection<CommentProjection>?> GetCommentsAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        var wantedSlug = ArticleSlug.Rehydrate(slug);

        var articleId = await dbContext.Articles.AsNoTracking()
            .Where(article => article.Slug == wantedSlug)
            .Select(article => (ArticleId?)article.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (articleId is null)
        {
            return null;
        }

        var rows = await dbContext.Comments.AsNoTracking()
            .Where(comment => comment.ArticleId == articleId.Value)
            .OrderBy(comment => comment.Id)
            .Select(comment => new CommentRow(
                comment.Id,
                comment.Body,
                comment.CreatedAtUtc,
                comment.UpdatedAtUtc,
                comment.AuthorId))
            .ToListAsync(cancellationToken);

        return rows.ConvertAll(row => new CommentProjection(
            row.Id.Value,
            row.Body.Value,
            row.CreatedAt,
            row.UpdatedAt,
            row.AuthorId.Value));
    }

    /// <summary>
    /// Projects to value objects rather than to their raw values: the columns are value-converted,
    /// so unwrapping them has to happen after materialization, not inside the query.
    /// </summary>
    private IQueryable<ArticleRow> Project(IQueryable<Article> articles, Guid? viewerId)
    {
        var viewer = viewerId is { } value ? UserId.From(value) : (UserId?)null;

        return articles.Select(article => new ArticleRow(
            article.Slug,
            article.Title,
            article.Description,
            article.Body,
            article.Tags.Select(tag => tag.Value).ToList(),
            article.CreatedAtUtc,
            article.UpdatedAtUtc,
            viewer != null && dbContext.ArticleFavorites
                .Any(favorite => favorite.ArticleId == article.Id && favorite.UserId == viewer),
            dbContext.ArticleFavorites.Count(favorite => favorite.ArticleId == article.Id),
            article.AuthorId));
    }

    private static ArticleProjection ToProjection(ArticleRow row) => new(
        row.Slug.Value,
        row.Title.Value,
        row.Description.Value,
        row.Body.Value,
        row.TagList,
        row.CreatedAt,
        row.UpdatedAt,
        row.Favorited,
        row.FavoritesCount,
        row.AuthorId.Value);

    private sealed record ArticleRow(
        ArticleSlug Slug,
        ArticleTitle Title,
        ArticleDescription Description,
        ArticleBody Body,
        List<string> TagList,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        bool Favorited,
        int FavoritesCount,
        UserId AuthorId);

    private sealed record CommentRow(
        CommentId Id,
        CommentBody Body,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        UserId AuthorId);
}

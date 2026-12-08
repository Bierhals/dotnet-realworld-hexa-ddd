using Conduit.Articles.Domain;
using Conduit.Articles.Domain.Rules;
using Conduit.Articles.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Conduit.Articles.Infrastructure.Persistence.Configurations;

public sealed class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("Articles");

        builder.HasKey(article => article.Id);
        builder.Property(article => article.Id)
            .HasConversion(id => id.Value, value => ArticleId.Rehydrate(value.ToString()))
            .ValueGeneratedNever();

        builder.Property(article => article.Slug)
            .HasConversion(slug => slug.Value, value => ArticleSlug.Rehydrate(value))
            .HasMaxLength(ArticleSlug.MaximumLength)
            .IsRequired();
        builder.HasIndex(article => article.Slug);

        builder.Property(article => article.Title)
            .HasConversion(title => title.Value, value => ArticleTitle.Rehydrate(value))
            .HasMaxLength(ArticleTitleLengthIsInRange.MaximumLength)
            .IsRequired();

        builder.Property(article => article.Description)
            .HasConversion(description => description.Value, value => ArticleDescription.Rehydrate(value))
            .HasMaxLength(ArticleDescriptionLengthIsInRange.MaximumLength)
            .IsRequired();

        builder.Property(article => article.Body)
            .HasConversion(body => body.Value, value => ArticleBody.Rehydrate(value))
            .IsRequired();

        // The author's user id, a plain column: accounts live in the Identity module.
        builder.Property(article => article.AuthorId)
            .HasConversion(id => id.Value, value => UserId.From(value))
            .IsRequired();
        builder.HasIndex(article => article.AuthorId);

        builder.Property(article => article.CreatedAtUtc).IsRequired();
        builder.Property(article => article.UpdatedAtUtc).IsRequired();

        // Two changes to one article that start from the same state must not both succeed: they would
        // announce the same revision with different content, and receivers keep whichever they see
        // first. The second one fails and has to start over.
        builder.Property(article => article.Revision).IsRequired().IsConcurrencyToken();

        // A tag on an article is just a name, so the aggregate holds plain tag names and the
        // mapping - not the domain - is what spreads them over their own table.
        builder.OwnsMany(article => article.Tags, tag =>
        {
            tag.ToTable("ArticleTags");
            tag.WithOwner().HasForeignKey("ArticleId");
            tag.Property(tagName => tagName.Value)
                .HasColumnName("TagName")
                .HasMaxLength(TagNameLengthIsInRange.MaximumLength);
            tag.HasKey("ArticleId", "Value");
        });
        builder.Navigation(article => article.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(article => article.DomainEvents);
    }
}

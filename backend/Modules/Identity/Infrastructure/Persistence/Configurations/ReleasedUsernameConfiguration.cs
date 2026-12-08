using Conduit.Identity.Domain;
using Conduit.Identity.Domain.Rules;
using Conduit.Identity.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Conduit.Identity.Infrastructure.Persistence.Configurations;

public sealed class ReleasedUsernameConfiguration : IEntityTypeConfiguration<ReleasedUsername>
{
    public void Configure(EntityTypeBuilder<ReleasedUsername> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .HasColumnName("Username")
            .HasConversion(username => username.Value, value => Username.Rehydrate(value))
            .HasMaxLength(UsernameLengthIsInRange.MaximumLength)
            .ValueGeneratedNever();

        builder.Property(r => r.ReleasedAtUtc).IsRequired();
    }
}

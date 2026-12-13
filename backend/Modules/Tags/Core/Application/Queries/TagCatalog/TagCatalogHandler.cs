using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Conduit.Shared.Application.Cqrs;
using Conduit.Shared.Domain;

namespace Conduit.Tags.Core.Application.Queries.TagCatalog;

public sealed class TagCatalogHandler(ITagsReadRepository tagsReadRepository)
    : IQueryHandler<TagCatalogQuery, IReadOnlyCollection<string>>
{
    // No implicit conversion from an interface type (CS0266).
    public async Task<Result<IReadOnlyCollection<string>>> Handle(TagCatalogQuery query, CancellationToken cancellationToken) =>
        new Succeeded<IReadOnlyCollection<string>>(await tagsReadRepository.GetTagNamesAsync(cancellationToken));
}

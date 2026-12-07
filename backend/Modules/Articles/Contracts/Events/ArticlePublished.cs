using Conduit.Shared.Contracts;

namespace Conduit.Articles.Contracts.Events;

public sealed record ArticlePublished(ArticleSnapshot Article) : IIntegrationEvent;

using Conduit.Shared.Contracts;

namespace Conduit.Articles.Contracts.Events;

public sealed record ArticleEdited(ArticleSnapshot Article) : IIntegrationEvent;

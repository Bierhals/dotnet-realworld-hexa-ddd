using System.Threading;
using System.Threading.Tasks;
using Conduit.Articles.Application.Commands.RenameAuthor;
using Conduit.Articles.Application.UnitTests.TestDoubles;
using Conduit.Articles.Domain.ValueObjects;
using ErrorOr;
using Shouldly;

namespace Conduit.Articles.Application.UnitTests.Commands.RenameAuthor;

public class RenameAuthorHandlerTests
{
    private readonly FakeAuthorRenaming _renaming = new();

    private Task<ErrorOr<Success>> Rename(string previousUsername, string username) =>
        new RenameAuthorHandler(_renaming)
            .Handle(new RenameAuthorCommand { PreviousUsername = previousUsername, Username = username }, CancellationToken.None);

    [Fact]
    public async Task Moves_everything_from_the_previous_username_to_the_new_one()
    {
        var result = await Rename("alice", "alicia");

        result.IsError.ShouldBeFalse();
        _renaming.Renames.ShouldHaveSingleItem().ShouldBe((Username.Rehydrate("alice"), Username.Rehydrate("alicia")));
    }

    [Fact]
    public async Task Rejects_an_invalid_username_without_renaming_anything()
    {
        var result = await Rename("alice", "");

        result.IsError.ShouldBeTrue();
        _renaming.Renames.ShouldBeEmpty();
    }
}

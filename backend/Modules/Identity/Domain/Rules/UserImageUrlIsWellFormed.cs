using System;
using Conduit.Shared.Domain;

namespace Conduit.Identity.Domain.Rules;

public sealed class UserImageUrlIsWellFormed : IBusinessRule
{
    private readonly string _url;
    public UserImageUrlIsWellFormed(string url) => _url = url;

    public Result<Success> Check()
    {
        var urlIsWellFormed = Uri.IsWellFormedUriString(_url, UriKind.Absolute);

        return !urlIsWellFormed
            ? Error.Validation("UserImage.InvalidImage", "The user image must have a valid URL.")
            : Result.Success;
    }
}

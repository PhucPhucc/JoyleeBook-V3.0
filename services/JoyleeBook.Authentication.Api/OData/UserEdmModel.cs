using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;
using JoyleeBook.Authentication.Api.DTOs.Responses;

namespace JoyleeBook.Authentication.Api.OData;

public static class UserEdmModel
{
    public const string RoutePrefix = "api/users/odata";
    public const string UsersEntitySet = "Users";
    public const int MaxPageSize = 100;

    public static IEdmModel Build()
    {
        var builder = new ODataConventionModelBuilder();
        builder.EntitySet<UserQueryItem>(UsersEntitySet).EntityType.HasKey(user => user.Id);
        return builder.GetEdmModel();
    }
}

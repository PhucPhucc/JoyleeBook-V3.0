using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using JoyleeBook.Authentication.Api.Constants;
using JoyleeBook.Authentication.Api.DTOs.Responses;
using JoyleeBook.Authentication.Api.OData;
using JoyleeBook.Authentication.Api.Services.Interfaces;

namespace JoyleeBook.Authentication.Api.Controllers;

[Authorize(Roles = UserRoles.Admin)]
[Route(UserEdmModel.RoutePrefix)]
public sealed class UsersODataController(IUserManagementService userManagement) : ODataController
{
    // Example: GET /api/users/odata/Users?$filter=Role eq 'Author'&$orderby=CreatedAtUtc desc&$top=10&$count=true
    [HttpGet(UserEdmModel.UsersEntitySet)]
    [EnableQuery(
        MaxTop = UserEdmModel.MaxPageSize,
        PageSize = UserEdmModel.MaxPageSize,
        AllowedQueryOptions = AllowedQueryOptions.Filter
            | AllowedQueryOptions.OrderBy
            | AllowedQueryOptions.Top
            | AllowedQueryOptions.Skip
            | AllowedQueryOptions.Count
            | AllowedQueryOptions.Select)]
    [ProducesResponseType<IEnumerable<UserQueryItem>>(StatusCodes.Status200OK)]
    public IQueryable<UserQueryItem> Get() => userManagement.Query();
}

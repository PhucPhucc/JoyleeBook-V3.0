using JoyleeBook.Web.Models.Authentication;

namespace JoyleeBook.Web.Interfaces;

public interface IAuthSessionStore
{
    ValueTask<BrowserAuthSession?> GetAsync(CancellationToken cancellationToken = default);
    ValueTask SetAsync(BrowserAuthSession session, CancellationToken cancellationToken = default);
    ValueTask ClearAsync(CancellationToken cancellationToken = default);
}

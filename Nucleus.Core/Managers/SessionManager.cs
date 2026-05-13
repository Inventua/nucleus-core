using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Core.DataProviders;
using Nucleus.Data.Common;

namespace Nucleus.Core.Managers;

/// <summary>
/// Class used to access/manage user sessions.
/// </summary>
/// <remarks>
/// User sessions are not cached.  This allows us to immediately log a user out, if required.
/// </remarks>
public class SessionManager : ISessionManager
{
  private IDataProviderFactory DataProviderFactory { get; }
  private ICacheManager CacheManager { get; }
  IEventDispatcher EventManager { get; }

  private IUserManager UserManager { get; }
  private IOptions<Authentication.AuthenticationOptions> Options { get; }

  public SessionManager(IDataProviderFactory dataProviderFactory, IEventDispatcher eventManager, IUserManager userManager, ICacheManager cacheManager, IOptions<Authentication.AuthenticationOptions> options)
  {
    this.DataProviderFactory = dataProviderFactory;
    this.EventManager = eventManager;
    this.UserManager = userManager;
    this.CacheManager = cacheManager;
    this.Options = options;
  }

  /// <summary>
  /// Create a new <see cref="UserSession"/> with default values.
  /// </summary>
  /// <returns></returns>
  /// <remarks>
  /// This function does not save the new <see cref="UserSession"/> to the database.  Call <see cref="Save(Site, UserSession)"/> to save the role group.
  /// </remarks>
  public Task<UserSession> CreateNew(Site site, User user, Boolean rememberMe, System.Net.IPAddress remoteIpAddress)
  {
    if (rememberMe)
    {
      return Task.FromResult(new UserSession(site, user, rememberMe, remoteIpAddress, DateTime.UtcNow.Add(this.Options.Value.LongExpiryTimeSpan), false));
    }
    else
    {
      return Task.FromResult(new UserSession(site, user, rememberMe, remoteIpAddress, DateTime.UtcNow.Add(this.Options.Value.ExpiryTimeSpan), !this.Options.Value.ExpiryTimeSpan.Equals(TimeSpan.Zero)));
    }
  }

  /// <summary>
  /// Set the specified <see cref="UserSession"/> as active by updating the expiry date and saves the session.
  /// </summary>
  /// <param name="userSession"></param>
  public async Task EnableSession(UserSession userSession) 
  {
    if (userSession.IsPersistent) 
    {
      userSession.ExpiryDate = DateTime.UtcNow.Add(this.Options.Value.LongExpiryTimeSpan);
    }
    else
    {
      userSession.ExpiryDate = DateTime.UtcNow.Add(this.Options.Value.ExpiryTimeSpan);
    }

    await this.Save(userSession);
  }

  /// <summary>
  /// Retrieve an existing <see cref="UserSession"/> from the database.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="sessionId"></param>
  /// <returns></returns>
  public async Task<UserSession> Get(Site site, Guid sessionId)
  {
    string cacheKey = GetCacheKey(site.Id, sessionId);
    return await this.CacheManager.SessionCache().GetAsync(cacheKey, async id =>
    {
      using (ISessionDataProvider provider = this.DataProviderFactory.CreateProvider<ISessionDataProvider>())
      {
        return await provider.GetUserSession(site, sessionId);
      }
    });
  }

  private string GetCacheKey(Guid siteId, Guid sessionId)
  {
    return $"{siteId}-{sessionId}";
  }

  /// <summary>
  /// Delete the specified <see cref="UserSession"/> from the database.
  /// </summary>
  /// <param name="userSession"></param>
  public async Task Delete(UserSession userSession)
  {
    string cacheKey = GetCacheKey(userSession.SiteId, userSession.Id);
    using (ISessionDataProvider provider = this.DataProviderFactory.CreateProvider<ISessionDataProvider>())
    {
      await provider.DeleteUserSession(userSession);
    }

    this.CacheManager.SessionCache().Remove(cacheKey);
  }

  /// <summary>
  /// Create or update the specified <see cref="UserSession"/>.
  /// </summary>
  /// <param name="site"></param>
  /// <param name="userSession"></param>
  public async Task Save(UserSession userSession)
  {
    using (ISessionDataProvider provider = this.DataProviderFactory.CreateProvider<ISessionDataProvider>())
    {
      await provider.SaveUserSession(userSession);
    }
  }

  public async Task<int> DeleteExpiredSessions()
  {
    using (ISessionDataProvider provider = this.DataProviderFactory.CreateProvider<ISessionDataProvider>())
    {
      return await provider.DeleteExpiredSessions();
    }
  }

  public async Task SignIn(UserSession userSession, HttpContext httpContext, string returnUrl)
  {
    await Save(userSession);

    Site site;
    User user;

    using (ILayoutDataProvider provider = this.DataProviderFactory.CreateProvider<ILayoutDataProvider>())
    {
      site = await provider.GetSite(userSession.SiteId);
    }

    using (IUserDataProvider provider = this.DataProviderFactory.CreateProvider<IUserDataProvider>())
    {
      user = await provider.GetUser(userSession.UserId);
      if (user.Secrets == null)
      {
        user.Secrets = new();
      }
    }

    user.Secrets.LastLoginDate = DateTime.UtcNow;
    await this.UserManager.SaveSecrets(user);

    List<Claim> claims = new();

    claims.Add(new Claim(ClaimTypes.Name, user.UserName));
    claims.Add(new Claim(Nucleus.Abstractions.Authentication.Constants.SESSION_ID_CLAIMTYPE, userSession.Id.ToString()));

    ClaimsIdentity claimsIdentity = new(claims, Nucleus.Abstractions.Authentication.Constants.DEFAULT_AUTH_SCHEME);

    await httpContext.SignInAsync
    (
      Nucleus.Abstractions.Authentication.Constants.DEFAULT_AUTH_SCHEME,
      new ClaimsPrincipal(claimsIdentity),
      BuildAuthenticationProperties(userSession)
    );

    this.EventManager.RaiseEvent<UserSession, Abstractions.EventHandlers.SystemEventTypes.Login>(userSession);
  }

  public AuthenticationProperties BuildAuthenticationProperties(UserSession userSession)
  {
    return new()
    {
      AllowRefresh = true,
      IsPersistent = userSession.IsPersistent,
      IssuedUtc = DateTime.UtcNow,
      ExpiresUtc = userSession.IsPersistent ? userSession.ExpiryDate : null
    };
  }

  public async Task SignOut(HttpContext httpContext)
  {
    // The AuthenticationHandler manages deleting the session
    await httpContext.SignOutAsync(Nucleus.Abstractions.Authentication.Constants.DEFAULT_AUTH_SCHEME);
  }

  public async Task<long> CountUsersOnline(Site site)
  {
    using (ISessionDataProvider provider = this.DataProviderFactory.CreateProvider<ISessionDataProvider>())
    {
      return await provider.CountUsersOnline(site);
    }
  }
}

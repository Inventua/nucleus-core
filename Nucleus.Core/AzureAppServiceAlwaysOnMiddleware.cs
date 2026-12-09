using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Core.Layout;
using System.Threading.Tasks;

namespace Nucleus.Core;

/// <summary>
/// Middleware to handle Azure Always On pings.  This middleware responds with a 200 OK response and bypasses other processing if the User-Agent header 
/// indicates an Azure Always On ping.
/// </summary>
/// <remarks>
/// This middleware should be added to the pipeline before any other middleware that would process the request, so that Always On pings do not trigger 
/// any other processing or logging.
/// </remarks>
public class AzureAppServiceAlwaysOnMiddleware : Microsoft.AspNetCore.Http.IMiddleware
{
  private ILogger Logger { get; }

  public AzureAppServiceAlwaysOnMiddleware(ILogger<AzureAppServiceAlwaysOnMiddleware> logger)
  {
    this.Logger = logger;
  }

  public async Task InvokeAsync(HttpContext context, RequestDelegate next)
  {
    if (context.Request.Headers.UserAgent.ToString() == "AlwaysOn") 
    {
      this.Logger.LogTrace("Received Azure App Service AlwaysOn ping.  Responding with 200 OK.");
      context.Response.StatusCode = 200;
      await context.Response.WriteAsync("OK");
      return;
    }
    await next(context);
  }
}

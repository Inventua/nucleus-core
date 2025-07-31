using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Nucleus.Abstractions.Conversion;

/// <summary>
/// Handles token replacement by calling all <see cref="ITokenReplacer"> implementations.
/// </summary>
/// <remarks>
/// The token pattern is: [token,format,default]
/// token is required, format and default are optional. To specify a token and default (but no format), use a token with an empty
/// format and a default value, like: [mytoken,,my-default-value]
/// 
/// To specify a format with a comma in it, escape the comma character with the escape character '\'. 
/// For example: [User.Name,Hello {0}\,,Anonymous User]
/// 
/// The default value can be the literal value "null". If the default value is null and the token replacer 
/// cannot determine a replacement value, the token will be replaced with an empty string.
/// For example: [User.Name,Hello {0}\,,null]
/// </remarks>
public class TokenReplacementHandler : ITokenReplacementHandler
{
  private IHttpContextAccessor HttpContextAccessor { get; }
  private IEnumerable<ITokenReplacer> TokenReplacementServices { get; }
  private ILogger Logger { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="TokenReplacementHandler"/> class.
  /// </summary>
  /// <param name="tokenReplacementServices"></param>
  /// <param name="logger"></param> 
  public TokenReplacementHandler(IHttpContextAccessor httpContextAccessor, IEnumerable<ITokenReplacer> tokenReplacementServices, ILogger<TokenReplacementHandler> logger)
  {
    this.HttpContextAccessor = httpContextAccessor;
    this.TokenReplacementServices = tokenReplacementServices;
    this.Logger = logger;
  }

  /// <summary>
  /// Replaces tokens in the provided value using all registered token replacement services.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>  
  public string ReplaceTokens(string content)
  {
    return (content == null || string.IsNullOrEmpty(content))
    ? content
    : Regex.Replace(content, @"\[(?<token>[^,\]]+)(,)?(?<format>(?:[^\\\],]|\\,)*)(,)?(?<default>[^\]]+)?\]", MatchEvaluator);    
  }

  /// <summary>
  /// Evaluates a regex match from the and returns a replacement value for the token from a <see cref="ITokenReplacer"/> 
  /// implementation. If no token replacer is found for the token, return the value of the original match.
  /// </summary>
  /// <param name="match"></param>
  /// <returns></returns>
  private string MatchEvaluator(Match match)
  {
    string token = match.Groups["token"].Value;
    string format = match.Groups["format"].Value.Replace(@"\,", ",");
    string defaultValue = match.Groups["default"]?.Value;

    foreach (ITokenReplacer service in this.TokenReplacementServices)
    {
      try
      {
        if (service.CanReplaceToken(token))
        {
          return service.ReplaceToken(token, format, defaultValue == "null" ? null : defaultValue);
        }
      }
      catch (FormatException ex)
      {
        this.Logger.LogError(ex, "Error processing token replacement on route '{Page}'. Invalid format for token '{Token}', format '{Format}', default value '{DefaultValue}'.", this.HttpContextAccessor.HttpContext.Request.Path, token, format, defaultValue);        
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error processing token replacement on route '{Page}' for token '{Token}', format '{Format}', default value '{DefaultValue}'.", this.HttpContextAccessor.HttpContext.Request.Path, token, format, defaultValue);
      }
    }

    // no token replacer found for the token, return the original match
    return match.Value;
  }

  /// <summary>
  /// Lists all available tokens from all registered token replacement services.
  /// </summary>
  /// <returns></returns>
  public IEnumerable<string> ListTokens()
  {
    return this.TokenReplacementServices
      .SelectMany(service => service.ListTokens())
      .OrderBy(name => name)
      .Distinct(StringComparer.OrdinalIgnoreCase);
  }
}

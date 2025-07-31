using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Conversion;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Core.Services.Tokens;

/// <summary>
/// Provides token replacement functionality for general-purpose and Nucleus core-related tokens.
/// </summary>
public class CoreTokenReplacer : ITokenReplacer
{
  private ILogger<CoreTokenReplacer> Logger { get; }
  private DataModel Data { get; }

  private class DataModel
  {
    public Context NucleusContext { get; init; }

    public IHttpContextAccessor HttpContextAccessor { get; init; }
  }

  /// <summary>
  /// Tokens and evaluation functions that can be handled by this token replacer. We use a dictionary to map token names to their 
  /// evaluation functions so that the token names can be case-insensitive, to prevent unintended leakage of information (we don't 
  /// use reflection) and for performance.
  /// </summary>
  private static readonly Dictionary<string, Func<DataModel, string, string, string, string>> TOKEN_REPLACEMENTS = new(StringComparer.OrdinalIgnoreCase)
  {
    {
      "DateTime", (data, token, format, defaultValue) =>
        FormatDateTime(System.TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, data.HttpContextAccessor.HttpContext.Request.GetUserTimeZone()), format, defaultValue)
    },
    {
      "DateTime.UTC", (data, token, format, defaultValue) =>
        FormatDateTime(DateTime.UtcNow, format, defaultValue)
    },
    {
      "DateTime.Server", (data, token, format, defaultValue) =>
        FormatDateTime(DateTime.Now, format, defaultValue)
    },

    {
      "Site.Name", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Site?.Name, format, defaultValue)
    },
    {
      "Site.Alias", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Site?.DefaultSiteAlias?.Alias, format, defaultValue)
    },
    {
      "Site.Url", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Site?.AbsoluteUrl(data.HttpContextAccessor.HttpContext.Request.IsHttps), format, defaultValue)
    },

    {
      "Page.Name", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page?.Name, format, defaultValue)
    },
    {
      "Page.Description", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page ?.Description, format, defaultValue)
    },
    {
      "Page.Keywords", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page?.Keywords, format, defaultValue)
    },
    {
      "Page.Url", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Site?.AbsoluteUrl(data.NucleusContext.Page, data.HttpContextAccessor.HttpContext.Request.IsHttps), format, defaultValue)
    },
    {
      "Page.RelativeUrl", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page.DefaultPageRoute()?.Path, format, defaultValue)
    },
    {
      "Page.LinkUrl", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page?.LinkUrl, format, defaultValue)
    },
    {
      "Page.Title", (data, token, format, defaultValue) =>
        FormatString(data.NucleusContext.Page?.Title, format, defaultValue)
    },
    {
      "Page.DateAdded", (data, token, format, defaultValue) =>
        FormatDateTime(data.NucleusContext.Page?.DateAdded, format, defaultValue)
    },
    {
      "Page.DateChanged", (data, token, format, defaultValue) =>
        FormatDateTime(data.NucleusContext.Page?.DateChanged, format, defaultValue)
    },
    {
      "Page.DateUpdated", (data, token, format, defaultValue) =>
        FormatDateTime(data.NucleusContext.Page?.DateChanged ?? data.NucleusContext.Page?.DateAdded, format, defaultValue)
    },
    {
      "User.Name", (data, token, format, defaultValue) =>
        FormatString
        (
          data.HttpContextAccessor.HttpContext.User.Identity.IsAuthenticated 
            ? data.HttpContextAccessor.HttpContext.User.Identity?.Name 
            : defaultValue, 
          format, 
          defaultValue
        )
    },
    {
      "Connection.RemoteIpAddress", (data, token, format, defaultValue) =>
        FormatString(data.HttpContextAccessor.HttpContext.Connection?.RemoteIpAddress?.ToString(), format, defaultValue)
    },
    {
      "Connection.RemoteIpAddress.IPV4", (data, token, format, defaultValue) =>
        FormatString(data.HttpContextAccessor.HttpContext.Connection?.RemoteIpAddress.MapToIPv4()?.ToString(), format, defaultValue)
    },
    {
      "Connection.RemoteIpAddress.IPV6", (data, token, format, defaultValue) =>
        FormatString(data.HttpContextAccessor.HttpContext.Connection?.RemoteIpAddress.MapToIPv6()?.ToString(), format, defaultValue)
    },
  };

  /// <summary>
  /// Initializes a new instance of the <see cref="CoreTokenReplacer"/> class.
  /// </summary>
  /// <param name="httpContextAccessor"></param>
  /// <param name="context"></param>
  /// <param name="logger"></param>
  public CoreTokenReplacer(IHttpContextAccessor httpContextAccessor, Context nucleusContext, ILogger<CoreTokenReplacer> logger)
  {    
    this.Data = new()
    {
      NucleusContext = nucleusContext,
      HttpContextAccessor = httpContextAccessor
    };

    this.Logger = logger;
  }

  /// <summary>
  /// Returns whether the token specified by <paramref name="token"/> can be replaced by this token replacer.
  /// </summary>
  /// <param name="token"></param>
  /// <returns></returns>
  public Boolean CanReplaceToken(string token) => TOKEN_REPLACEMENTS.ContainsKey(token);

  /// <summary>
  /// List all tokens that can be replaced by this token replacer. 
  /// </summary>
  /// <returns></returns>
  public IEnumerable<string> ListTokens() => TOKEN_REPLACEMENTS.Keys;

  /// <summary>
  /// Returns a replacement value for the specified token. If the token is not recognized, throws an exception.
  /// </summary>
  /// <param name="token"></param>
  /// <param name="format"></param>
  /// <param name="defaultValue"></param>
  /// <returns></returns>
  /// <remarks>
  /// Callers should call <see cref="CanReplaceToken(string)"/> before calling ReplaceToken.
  /// </remarks>
  public string ReplaceToken(string token, string format, string defaultValue)
  {
    if (!string.IsNullOrEmpty(token) && TOKEN_REPLACEMENTS.TryGetValue(token, out var replacementFunc))
    {
      return replacementFunc(this.Data, token, format, defaultValue); 
    }

    throw new InvalidOperationException($"Token '{token}' is not handled by {this.GetType().Name}.");
  }

  /// <summary>
  /// Returns the formatted value of <paramref name="value"/> using the format specified by <paramref name="format"/>. If the value 
  /// is null or empty, returns <paramref name="defaultValue"/>.
  /// </summary>
  /// <param name="value"></param>
  /// <param name="format"></param>
  /// <param name="defaultValue"></param>
  /// <returns></returns>
  private static string FormatString(string value, string format, string defaultValue)
  {
    if (string.IsNullOrEmpty(value))
    {
      return defaultValue;
    }
    if (string.IsNullOrEmpty(format))
    {
      return value;
    }

    return string.Format(format, value);
  }

  /// <summary>
  /// Returns the formatted value of <paramref name="value"/> using the format specified by <paramref name="format"/>. If the value
  /// is null, returns <paramref name="defaultValue"/>.
  /// </summary>
  /// <param name="value"></param>
  /// <param name="format"></param>
  /// <param name="defaultValue"></param>
  /// <returns></returns>
  private static string FormatDateTime(DateTime? value, string format, string defaultValue)
  {
    if (value == null)
    {
      return defaultValue;
    }
    if (string.IsNullOrEmpty(format))
    {
      return value.Value.ToString();
    }
    return value.Value.ToString(format);
  }
}

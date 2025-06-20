using System;
using Microsoft.AspNetCore.Http;

namespace Nucleus.Extensions;

/// <summary>
/// Extension for generating and retrieving the nonces for a HTTP request. 
/// </summary>
public static class NonceExtensions
{
  /// <summary>
  /// Retrieves the nonce for the current HTTP request. If no nonce is found, a new one is generated and 
  /// stored in the request Items dictionary.
  /// </summary>
  /// <param name="httpContext"></param>
  /// <returns></returns>
  public static string Nonce(this HttpContext httpContext)
  {
    if (httpContext.Items.TryGetValue("nonce", out object nonce))
    {
      return nonce.ToString();
    }
    else
    {
      // no nonce is found for the request, generate a new one and store it in the request Items dictionary.

      // generate a random 128 bit nonce and convert it to a string
      string newNonce = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));

      httpContext.Items["nonce"] = newNonce;
      return newNonce;
    }
  }
}

using System;
using Microsoft.AspNetCore.Http;

namespace Nucleus.Extensions;

public static class NonceExtensions
{
  public static string Nonce(this HttpContext httpContext)
  {
    if (httpContext.Items.TryGetValue("nonce", out object nonce))
    {
      return nonce.ToString();
    }
    else
    {
      // If no nonce is found, generate a new one and store it in the context.
      string newNonce = Guid.NewGuid().ToString();
      httpContext.Items["nonce"] = newNonce;
      return newNonce;
    }
  }
}

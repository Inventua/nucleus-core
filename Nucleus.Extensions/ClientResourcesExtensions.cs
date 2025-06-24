using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Nucleus.Abstractions.Models.ClientResources;

namespace Nucleus.Extensions;

/// <summary>
///  
/// </summary>
public static class ClientResourcesExtensions
{
  /// <summary>
  /// Retrieves the ClientResources object from the HttpContext.Items collection.
  /// </summary>
  /// <param name="context"></param>
  /// <returns></returns>
  /// <exception cref="ArgumentNullException"></exception>
  public static ClientResources GetClientResources(this HttpContext context)
  {
    ArgumentNullException.ThrowIfNull(context);

    // Check if the ClientResources object already exists in the HttpContext.Items
    if (!context.Items.ContainsKey(ClientResources.ITEMS_KEY))
    {
      // If not, create a new ClientResources object and add it to the HttpContext.Items
      context.Items[ClientResources.ITEMS_KEY] = new ClientResources();
    }
    // Return the ClientResources object from the HttpContext.Items
    return (ClientResources)context.Items[ClientResources.ITEMS_KEY];
  }
}

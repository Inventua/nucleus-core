using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Nucleus.Data.Common;
using Nucleus.LoadBalancing.DataProviders;

namespace Nucleus.LoadBalancing;

/// <summary>
/// Class which implemnents IXmlRepository to save and retrieve ASP.NET Core Data Protection keys in the database.
/// </summary>
/// <remarks>
/// This class/implementation is functionally similar to the ASP.NET <seealso cref="https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-9.0#persistkeystodbcontext">PersistKeysToDbContext</seealso> method.
/// but uses a Nucleus data provider rather than directly referencing a DbContext. 
/// This implementation exists because:
/// - Using a Nucleus data provider triggers database schema checking/table creation automatically.
/// - PersistKeysToDbContext uses an integer as the primary key and we prefer to use a Guid.
/// - Implementing our own IXmlRepository is very straightforward.
/// </remarks>
public class DataKeysRepository : IXmlRepository
{
  private IDataProviderFactory DataProviderFactory { get; }

  public DataKeysRepository(IDataProviderFactory dataProviderFactory)
  {
    this.DataProviderFactory = dataProviderFactory;
  }

  IReadOnlyCollection<XElement> IXmlRepository.GetAllElements()
  {
    using (ILoadBalancingDataProvider provider = this.DataProviderFactory.CreateProvider<ILoadBalancingDataProvider>())
    {
      return provider.ListDataKeys().Select(key => XElement.Parse(key.Xml)).ToList();
    }
  }

  void IXmlRepository.StoreElement(XElement element, string friendlyName)
  {
    using (ILoadBalancingDataProvider provider = this.DataProviderFactory.CreateProvider<ILoadBalancingDataProvider>())
    {
      provider.SaveDataKey(new() { FriendlyName=friendlyName, Xml = element.ToString(SaveOptions.DisableFormatting) });
    }
  }
}

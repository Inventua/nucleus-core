using Nucleus.Abstractions.Models;

namespace Nucleus.Abstractions.Mail;

/// <summary>
/// Creates instances of ISmsClient
/// </summary>
public interface ISmsClientFactory
{
  /// <summary>
  /// Create a new SMS client. The provider type is that which is configured for the specifed site.
  /// </summary>
  /// <param name="site"></param>
  /// <returns>
  /// A new instance of <see cref="ISmsClient"/>.
  /// </returns>

  public ISmsClient Create(Site site);
}

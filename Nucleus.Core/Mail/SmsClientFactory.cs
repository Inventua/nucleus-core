using System;
using System.Collections.Generic;
using System.Linq;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Core.Mail;

public class SmsClientFactory : ISmsClientFactory
{
  private IEnumerable<ISmsClient> SmsClients { get; }

  public SmsClientFactory(IEnumerable<ISmsClient> SmsClients)
  {
    this.SmsClients = SmsClients;
  }

  /// <summary>
  /// Create a new instance of the <see cref="ISmsClient"/> which is configured for the specifed site.
  /// </summary>
  /// <param name="site"></param>
  /// <returns></returns>

  public ISmsClient Create(Site site)
  {
    ISmsClient smsClient = this.SmsClients
      .Where(client => client.GetType().ShortTypeName() == site.GetSmsClientType())
      .FirstOrDefault();

    if (smsClient == null)
    {
      throw new InvalidOperationException("No Sms client is configured for this site.");
    }

    smsClient.Site = site;
    return smsClient;
  }
}

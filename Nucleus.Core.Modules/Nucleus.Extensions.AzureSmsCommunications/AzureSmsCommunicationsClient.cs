using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;
using Nucleus.Extensions.Razor;

namespace Nucleus.Extensions.AzureSmsCommunications;

/// <summary>
/// SMS client for AzureSmsCommunications service.
/// </summary>
[System.ComponentModel.DisplayName("Azure Sms Communications")]
public class AzureSmsCommunicationsClient : SmsClientBase
{
  private IOptions<AzureSmsCommunicationsOptions> Options { get; }
    
  public AzureSmsCommunicationsClient (Context context, IOptions<AzureSmsCommunicationsOptions> options)
  {
    this.Options = options;
  }

  public override string SettingsPath => "/Extensions/AzureSmsCommunications/Views/_AzureSmsCommunicationsSettings.cshtml";

  public override ISmsSettings GetSettings(Site site)
  {
    this.Options.Value.GetSettings(site);
    return this.Options.Value;    
  }

  public override void SetSettings(Site site, ISmsSettings settings)
  {
    (settings as AzureSmsCommunicationsOptions).SetSettings(site);
  }

  public override async Task Send<TModel>(MailTemplate template, TModel model, string to) where TModel : class
  {
    if (this.Site == null)
    {
      throw new InvalidOperationException($"{nameof(this.Site)} cannot be null");
    }

    // Get site settings
    this.Options.Value.GetSettings(this.Site);

    if (String.IsNullOrEmpty(this.Options.Value.Sender))
    {
      throw new InvalidOperationException("Message not sent because a sender SMS number is not configured for the site.");
    }

    Azure.Communication.Sms.SmsClient client = new(this.Options.Value.ConnectionString);

    await client.SendAsync
    (
      this.Options.Value.Sender, 
      to,
      await template.Body.ParseTemplate<TModel>(model)
    );

  }
}

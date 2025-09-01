using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;
using Nucleus.Extensions.Razor;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace Nucleus.Extensions.TwilioSms;

/// <summary>
/// SMS client for TwilioSms service.
/// </summary>
[System.ComponentModel.DisplayName("Twilio SMS")]
public class TwilioSmsClient : SmsClientBase
{
  private IOptions<TwilioSmsOptions> Options { get; }

  public TwilioSmsClient(Context context, IOptions<TwilioSmsOptions> options)
  {
    this.Options = options;
  }

  public override string SettingsPath => "/Extensions/TwilioSms/Views/_TwilioSmsSettings.cshtml";

  public override ISmsSettings GetSettings(Site site)
  {
    this.Options.Value.GetSettings(site);
    return this.Options.Value;
  }

  public override void SetSettings(Site site, ISmsSettings settings)
  {
    (settings as TwilioSmsOptions).SetSettings(site);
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

    TwilioClient.Init(this.Options.Value.AccountSid, this.Options.Value.AuthToken);

    CreateMessageOptions messageOptions = new ( to: new PhoneNumber(to) );

    messageOptions.From = new PhoneNumber(this.Options.Value.Sender);
    messageOptions.Body = await template.Body.ParseTemplate<TModel>(model);

    MessageResource message = await MessageResource.CreateAsync(messageOptions);
  }
}

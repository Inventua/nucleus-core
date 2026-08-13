using Nucleus.Abstractions.Models.Mail;

namespace Nucleus.Modules.Account.MfaProviders.Email.Models;

/// <summary>
/// Class used to send user information to the mail client - contains data used by a mail template.
/// </summary>
[MailTemplateDataModel()]
[System.ComponentModel.DisplayName("Email Multi-factor Authentication")]
public class MailTemplateData : Nucleus.Abstractions.Models.Mail.Template.UserMailTemplateData
{
  public string OneTimePassword { get; set; } 

  public int Period { get; set; }
}

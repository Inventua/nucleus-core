using Microsoft.AspNetCore.Mvc.ViewFeatures;
using static Nucleus.Web.Admin.ViewModels.ScheduledTaskEditor;

namespace Nucleus.Web.Admin.ViewModels;

public class CommunicationSettings
{
  public MailClientSettings MailSettings { get; set; } = new();
  public SmsClientSettings SmsSettings { get; set; } = new();

  public class MailClientSettings : CommunicationsClientSettings<Abstractions.Mail.IMailSettings>
  {
  }

  public class SmsClientSettings : CommunicationsClientSettings<Abstractions.Mail.ISmsSettings>
  {
  }

  public abstract class CommunicationsClientSettings<T> 
    where T : Abstractions.Mail.ICommunicationsClientSettings
  {
    public T Settings { get; set; }
  
    public string DefaultClientTypeName { get; set; }

    public string SendTestTo { get; set; }

    public IEnumerable<ServiceType> AvailableClientTypes { get; set; }

    public string SettingsPath { get; set; }

    public ViewDataDictionary SettingsViewData { get; set; }

    public string SettingsClassType { get; set; }
  }

}

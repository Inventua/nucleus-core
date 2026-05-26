using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Portable;
using Nucleus.Extensions;
using Nucleus.Web.Admin.ViewModels;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class MailSettingsController : Controller
{
  private Context Context { get; }

  private ISiteManager SiteManager { get; }

  private IMailClientFactory MailClientFactory { get; }
  private IEnumerable<IMailClient> MailClients { get; }

  private ISmsClientFactory SmsClientFactory { get; }
  private IEnumerable<ISmsClient> SmsClients { get; }

  private ILogger<MailSettingsController> Logger { get; }

  public MailSettingsController(Context context, ISiteManager siteManager, IMailClientFactory mailClientFactory, IEnumerable<IMailClient> mailClients, ISmsClientFactory smsClientFactory, IEnumerable<ISmsClient> smsClients, ILogger<MailSettingsController> logger)
  {
    this.Context = context;
    this.SiteManager = siteManager;
    this.MailClientFactory = mailClientFactory;
    this.MailClients = mailClients;
    this.SmsClientFactory = smsClientFactory;
    this.SmsClients = smsClients;
    this.Logger = logger;
  }

  /// <summary>
  /// Display the mail settings editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel(null));
  }

  /// <summary>
  /// Display the mail settings editor
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SelectMailClient(ViewModels.CommunicationSettings viewModel)
  {
    ModelState.Clear();
    return View("Index", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> Save(ViewModels.CommunicationSettings viewModel)
  {
    this.Context.Site.SetMailClientType(viewModel.MailSettings.DefaultClientTypeName);
    this.Context.Site.SetSmsClientType(viewModel.SmsSettings.DefaultClientTypeName);

    IMailClient mailClient = this.MailClients
      .Where(mailClient => viewModel.MailSettings.DefaultClientTypeName != null && mailClient.GetType().ShortTypeName() == viewModel.MailSettings.DefaultClientTypeName)
      .FirstOrDefault();

    if (mailClient != null)
    {
      mailClient.SetSettings(this.Context.Site, viewModel.MailSettings.Settings);
    }

    ISmsClient smsClient = this.SmsClients
      .Where(smsClient => viewModel.SmsSettings.DefaultClientTypeName != null && smsClient.GetType().ShortTypeName() == viewModel.SmsSettings.DefaultClientTypeName)
      .FirstOrDefault();

    if (smsClient != null)
    {
      smsClient.SetSettings(this.Context.Site, viewModel.SmsSettings.Settings);
    }

    await this.SiteManager.Save(this.Context.Site);

    return Ok();  
  }

  [HttpPost]
  public async Task<ActionResult> TestMailSettings(ViewModels.CommunicationSettings viewModel)
  {
    if (String.IsNullOrEmpty(viewModel.MailSettings.DefaultClientTypeName))
    {
      ModelState.Clear();
      ModelState.AddModelError<ViewModels.CommunicationSettings>(viewModel => viewModel.MailSettings.DefaultClientTypeName, "Please select a email client.");
      return BadRequest(ModelState);
    }

    if (String.IsNullOrEmpty(viewModel.MailSettings.SendTestTo))
    {
      ModelState.Clear();
      ModelState.AddModelError<ViewModels.CommunicationSettings>(viewModel => viewModel.MailSettings.SendTestTo, "Please enter a email address.");
      return BadRequest(ModelState);
    }    

    // we make a copy of the site object so that we aren't changing the values of the cached site object when testing settings.
    Site site = this.Context.Site.CopyTo<Site>();
    site.SetMailClientType(viewModel.MailSettings.DefaultClientTypeName);

    IMailClient mailClient = this.MailClients
      .Where(mailClient => viewModel.MailSettings.DefaultClientTypeName != null && mailClient.GetType().ShortTypeName() == viewModel.MailSettings.DefaultClientTypeName)
      .FirstOrDefault();

    if (mailClient != null)
    {
      mailClient.SetSettings(site, viewModel.MailSettings.Settings);
      // an existing connection string is not sent to the browser (we use a placeholder value) so we need to re-read it from settings
      viewModel.MailSettings.Settings = mailClient.GetSettings(site);
    }

    using (IMailClient client = this.MailClientFactory.Create(site))
    {
      try
      {
        client.Site = site;
        await client.Send(new Abstractions.Models.Mail.MailTemplate()
        {
          Subject = $"Email Configuration Test from {site.Name}, {DateTime.UtcNow}",
          Body = $"This email was generated as a test by the user {User.Identity.Name} at {DateTime.UtcNow}.  If you received it, then your site's email configuration is working correctly."
        },
          new object(),
          viewModel.MailSettings.SendTestTo);

        this.Logger.LogInformation("Test email sent to {EmailAddress}", viewModel.MailSettings.SendTestTo);
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error sending test email.");
        return BadRequest(ex.Message);
      }
    }

    return Json(new { Title = "Test Email Settings", Message = $"A test email was sent successfully to '{viewModel.MailSettings.SendTestTo}'.", Icon = "alert" });    
  }

  [HttpPost]
  public async Task<ActionResult> TestSmsSettings(ViewModels.CommunicationSettings viewModel)
  {
    if (String.IsNullOrEmpty(viewModel.SmsSettings.DefaultClientTypeName))
    {
      ModelState.Clear();
      ModelState.AddModelError<ViewModels.CommunicationSettings>(viewModel => viewModel.SmsSettings.DefaultClientTypeName, "Please select a SMS client.");
      return BadRequest(ModelState);
    }


    if (String.IsNullOrEmpty(viewModel.SmsSettings.SendTestTo))
    {
      ModelState.Clear();
      ModelState.AddModelError<ViewModels.CommunicationSettings>(viewModel => viewModel.SmsSettings.SendTestTo, "Please enter a SMS number.");
      return BadRequest(ModelState);
    }

    // we make a copy of the site object so that we aren't changing the values of the cached site object when testing settings.
    Site site = this.Context.Site.CopyTo<Site>();
    site.SetSmsClientType(viewModel.SmsSettings.DefaultClientTypeName);

    ISmsClient smsClient = this.SmsClients
      .Where(smsClient => viewModel.SmsSettings.DefaultClientTypeName != null && smsClient.GetType().ShortTypeName() == viewModel.SmsSettings.DefaultClientTypeName)
      .FirstOrDefault();

    if (smsClient != null)
    {
      smsClient.SetSettings(site, viewModel.SmsSettings.Settings);
      
      // an existing connection string is not sent to the browser (we use a placeholder value) so we need to re-read it from settings
      viewModel.SmsSettings.Settings = smsClient.GetSettings(site);
    }

    using (ISmsClient client = this.SmsClientFactory.Create(site))
    {
      try
      {
        client.Site = site;
        await client.Send(new Abstractions.Models.Mail.MailTemplate()
        {
          Subject = $"Sms Configuration Test from {site.Name}, {DateTime.UtcNow}",
          Body = $"This SMS was generated as a test by the user {User.Identity.Name} at {DateTime.UtcNow}.  If you received it, then your site's SMS configuration is working correctly."
        },
          new object(),
          viewModel.SmsSettings.SendTestTo);

        this.Logger.LogInformation("Test SMS sent to {smsAddress}", viewModel.SmsSettings.SendTestTo);
      }
      catch (Exception ex)
      {
        this.Logger.LogError(ex, "Error sending test SMS.");
        return BadRequest(ex.Message);
      }
    }

    return Json(new { Title = "Test SMS Settings", Message = $"A test SMS was sent successfully to '{viewModel.SmsSettings.SendTestTo}'.", Icon = "alert" });
  }

  private Task<ViewModels.CommunicationSettings> BuildViewModel(ViewModels.CommunicationSettings viewModel)
  {
    IMailClient mailClient = null;

    if (viewModel == null)
    {
      viewModel = new();
      viewModel.MailSettings.DefaultClientTypeName = this.Context.Site.GetMailClientType();
      viewModel.SmsSettings.DefaultClientTypeName = this.Context.Site.GetSmsClientType();
    }

    viewModel.MailSettings.AvailableClientTypes =
      this.MailClients
        .Select(mailClient => new ViewModels.ScheduledTaskEditor.ServiceType(mailClient.GetType().GetFriendlyName(), mailClient.GetType().ShortTypeName()));

    mailClient = this.MailClients
      .Where(mailClient => viewModel.MailSettings.DefaultClientTypeName != null && mailClient.GetType().ShortTypeName() == viewModel.MailSettings.DefaultClientTypeName)
      .FirstOrDefault();
    
    viewModel.MailSettings.SettingsPath = mailClient?.SettingsPath;

    if (mailClient != null)
    {
      // read the provider settings if the selected provider has changed
      IMailSettings settings = mailClient.GetSettings(this.Context.Site);
      if (viewModel.MailSettings.Settings == null || settings.GetType() != viewModel.MailSettings.Settings.GetType())
      {
        viewModel.MailSettings.Settings = settings;
      }
    }
    viewModel.MailSettings.SettingsClassType = viewModel.MailSettings.Settings?.GetType().ShortTypeName();

    viewModel.MailSettings.SettingsViewData = new(this.ViewData);
    viewModel.MailSettings.SettingsViewData.TemplateInfo.HtmlFieldPrefix = 
      $"{nameof(ViewModels.CommunicationSettings.MailSettings)}.{nameof(ViewModels.CommunicationSettings.MailSettings.Settings)}";

    ISmsClient smsClient = null;

    if (viewModel == null)
    {
      viewModel = new();
      viewModel.SmsSettings.DefaultClientTypeName = this.Context.Site.GetSmsClientType();
      viewModel.SmsSettings.DefaultClientTypeName = this.Context.Site.GetSmsClientType();
    }

    viewModel.SmsSettings.AvailableClientTypes =
      this.SmsClients
        .Select(smsClient => new ViewModels.ScheduledTaskEditor.ServiceType(smsClient.GetType().GetFriendlyName(), smsClient.GetType().ShortTypeName()));

    smsClient = this.SmsClients
      .Where(smsClient => viewModel.SmsSettings.DefaultClientTypeName != null && smsClient.GetType().ShortTypeName() == viewModel.SmsSettings.DefaultClientTypeName)
      .FirstOrDefault();

    viewModel.SmsSettings.SettingsPath = smsClient?.SettingsPath;

    if (smsClient != null)
    {      
      // read the provider settings if the selected provider has changed
      ISmsSettings settings = smsClient.GetSettings(this.Context.Site);
      if (viewModel.SmsSettings.Settings == null || settings.GetType() != viewModel.SmsSettings.Settings.GetType())
      {
        viewModel.SmsSettings.Settings = settings;
      }
    }

    viewModel.SmsSettings.SettingsClassType = viewModel.SmsSettings.Settings?.GetType().ShortTypeName();

    viewModel.SmsSettings.SettingsViewData = new(this.ViewData);
    viewModel.SmsSettings.SettingsViewData.TemplateInfo.HtmlFieldPrefix =
      $"{nameof(ViewModels.CommunicationSettings.SmsSettings)}.{nameof(ViewModels.CommunicationSettings.SmsSettings.Settings)}";

    return Task.FromResult(viewModel);
  }


}
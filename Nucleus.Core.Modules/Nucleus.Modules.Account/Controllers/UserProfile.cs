using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Logging;
using Nucleus.ViewFeatures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class UserProfileController : Controller
{
  private Context Context { get; }
    
  private IUserManager UserManager { get; }
    
  private IListManager ListManager { get; }
  
  private ISiteManager SiteManager { get; }
  
  private IEnumerable<IMfaProvider> MfaProviders { get; }
  private ILogger Logger { get; }

  public UserProfileController(Context context, IEnumerable<IMfaProvider> mfaProviders, IUserManager userManager, IListManager listManager, ISiteManager siteManager, ILogger<UserProfileController> logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.UserManager = userManager;
   
    this.ListManager = listManager;
    this.SiteManager = siteManager;
   
    this.Logger = logger;
  }

  [HttpGet]
  public async Task<ActionResult> Index(string returnUrl)
  {
    return View("UserProfile", await BuildUserProfileViewModel(returnUrl));
  }

  [HttpGet]
  public async Task<ActionResult> RefreshMfaProviders(ViewModels.UserProfile viewModel)
  {
    return View("_UserMfaProviders", await BuildUserProfileViewModel(viewModel));
  }

  [HttpGet]
  public ActionResult Edit()
  {
    return View("UserProfileSettings", new ViewModels.UserProfile());
  }

  [HttpPost]
  public async Task<ActionResult> SaveAccountSettings(ViewModels.UserProfile viewModel)
  {
    this.ControllerContext.ModelState.Remove($"{nameof(ViewModels.UserProfile.User)}.{nameof(ViewModels.UserProfile.User.UserName)}");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.UserProfile.User)}.{nameof(ViewModels.UserProfile.User.Profile)}");

    // repopulate user profile properties from the database.
    foreach (UserProfileValue profileValue in viewModel.User.Profile)
    {
      profileValue.UserProfileProperty = await this.SiteManager.GetUserProfileProperty(profileValue.UserProfileProperty.Id);
    }

    // validate user input.
    viewModel.Validate(this.ModelState, this.Logger);

    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    if (viewModel.User.Id != ControllerContext.HttpContext.User.GetUserId())
    {
      return BadRequest();
    }

    User existing = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());
    existing.Profile = viewModel.User.Profile;

    if (existing.IsSystemAdministrator)
    {
      await this.UserManager.SaveSystemAdministrator(existing);
    }
    else
    {
      await this.UserManager.Save(this.Context.Site, existing);
    }

    if (!Url.IsLocalUrl(viewModel.ReturnUrl)) viewModel.ReturnUrl = "";
    string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/") : viewModel.ReturnUrl;
    return ControllerContext.HttpContext.NucleusRedirect(location);
  }


  ////[HttpPost]
  ////public async Task<ActionResult> AddUserMfaProviderConfiguration(string provider)
  ////{
  ////  IMfaProvider mfaProvider = this.GetMfaProvider(provider);
  ////  if (mfaProvider == null)
  ////  {
  ////    return BadRequest("Invalid provider.");
  ////  }

  ////  User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

  ////  //UserMfaProviderConfiguration config = await mfaProvider.CreateConfiguration(this.Context.Site, loginUser);
  ////  MfaProviderUserSettings settings = await mfaProvider.CreateUserConfiguration(this.Context.Site, loginUser);

  ////  //await this.UserManager.SaveUserMfaConfiguration(loginUser, config);

  ////  return await mfaProvider.BeginAddUserConfiguration(this, this.Context.Site, loginUser, settings);
  ////}

  ////[HttpPost]
  ////public async Task<ActionResult> EditMfaProviderConfiguration(Guid id, [FromForm] string returnUrl)
  ////{
  ////  User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

  ////  UserMfaProviderConfiguration config = await this.UserManager.GetUserMfaConfiguration(loginUser, id);
  ////  if (config == null)
  ////  {
  ////    return BadRequest("Invalid provider configuration.");
  ////  }
  ////  else
  ////  {
  ////    IMfaProvider mfaProvider = this.GetMfaProvider(config.ProviderTypeName);
  ////    return await mfaProvider.BeginEditUserConfiguration(this, this.Context.Site, loginUser, await mfaProvider.GetUserSettings(config));
  ////  }
  ////}

  ////[HttpPost]
  ////public async Task<ActionResult> ProcessRequest(ViewModels.UserProfile viewModel) //, [FromForm(Name = nameof(ViewModels.UserProfile. ))] Dictionary<string, string> settings)
  ////{
  ////  //string emailAddress = "";
  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
  ////  if (loginUser == null)
  ////  {
  ////    return BadRequest();
  ////  }

  ////  UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.MfaProviderUserSettings.MfaConfigurationId);
  ////  if (mfaConfiguration == null)
  ////  {
  ////    return BadRequest("Invalid provider configuration.");
  ////  }
  ////  else
  ////  {
  ////    IMfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);
  ////    await mfaProvider.SendChallenge(this, this.Context.Site, loginUser, viewModel.MfaProviderUserSettings);

  ////    ////if (mfaConfiguration.ProviderTypeName == "Nucleus.Modules.Account.MfaProviders.Email.EmailMfaProvider")
  ////    ////{
  ////    ////  emailAddress = Request.Form["EmailAddress"];
  ////    ////}
  ////    ////else
  ////    ////{
  ////    ////  emailAddress = loginUser.Profile.Where(profile => profile.UserProfileProperty.TypeUri == System.Security.Claims.ClaimTypes.Email).FirstOrDefault().Value;
  ////    ////}

  ////    ////  //Dictionary<string, string> args = new()
  ////    ////  //{
  ////    ////  //  { "email", emailAddress }
  ////    ////  //};

  ////    ////  //return await mfaProvider.ProcessRequest(this, this.Context.Site, loginUser, mfaConfiguration, args);
  ////    ////string responseCode = await mfaProvider.GetResponse(this.Context.Site, await mfaProvider.GetUserSettings(mfaConfiguration));

  ////    ////using (IMailClient client = this.MailClientFactory.Create(this.Context.Site))
  ////    ////{
  ////    ////  try
  ////    ////  {
  ////    ////    client.Site = this.Context.Site;
  ////    ////    await client.Send(new Abstractions.Models.Mail.MailTemplate()
  ////    ////    {
  ////    ////      Subject = $"Your multi-factor sign in code to {this.Context.Site.Name} ",
  ////    ////      Body = $"Your sign in code is \n\n" +
  ////    ////      $"  {responseCode} \n\n" +
  ////    ////      $"{User.Identity.Name}, use this code to complete your sign in.  If this wasn't you, please change your password."
  ////    ////    },
  ////    ////      new object(),
  ////    ////      emailAddress);

  ////    ////    //this.Logger.LogInformation("Test email sent to {EmailAddress}", viewModel.MailSettings.SendTestTo);
  ////    ////  }
  ////    ////  catch (Exception ex)
  ////    ////  {
  ////    ////    this.Logger.LogError(ex, "Error sending multi-factor authentication email.");
  ////    ////    return BadRequest(ex.Message);
  ////    ////  }
  ////    ////}

  ////    ////return Json(new { Title = "Test Email Settings", Message = $"A test email was sent successfully to '{emailAddress}'.", Icon = "alert" });
  ////    return Ok();
  ////  }

  ////}

  ////[HttpPost]
  //////public async Task<ActionResult> SaveMfaSettings([FromForm] Guid mfaConfigurationId, [FromForm] string mfaProviderTypeName, [FromForm] string returnUrl) //[FromForm] string oneTimePassword,
  ////public async Task<ActionResult> SaveMfaProviderUserSettings(ViewModels.UserProfile viewModel) 
  ////{
  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
  ////  if (loginUser == null)
  ////  {
  ////    return BadRequest();
  ////  }

  ////  UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.MfaConfigurationId);
  ////  IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.MfaProviderTypeName);
  ////  if (mfaConfiguration == null)
  ////  {
  ////    mfaConfiguration = new();// await mfaProvider.CreateConfiguration(this.Context.Site, loginUser);
  ////  }

  ////  //Dictionary<string, string> args = new();
  ////  //foreach (KeyValuePair<string, Microsoft.Extensions.Primitives.StringValues> formData in Request.Form)
  ////  //{
  ////  //  args.Add(formData.Key, formData.Value);
  ////  //}

  ////  //await mfaProvider.ProcessRequest(this, this.Context.Site, loginUser, viewModel.MfaProviderUserSettings);
  ////  viewModel.MfaProviderUserSettings.SetSettings(mfaConfiguration);

  ////  await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

  ////  return View("UserProfile", await BuildUserProfileViewModel(viewModel.ReturnUrl));
  ////  //return Ok();
  ////  //if (await mfaProvider.VerifyResponse(this.Context.Site, oneTimePassword, mfaConfiguration))
  ////  //{
  ////  //  mfaConfiguration.Verified = true;
  ////  //  await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

  ////  //  //View("UserProfile", await BuildUserProfileViewModel(returnUrl));
  ////  //  return Ok();
  ////  //}
  ////  //else
  ////  //{
  ////  //  ModelState.AddModelError("OneTimePassword", "Invalid one time password");
  ////  //  return BadRequest(ModelState);
  ////  //}
  ////  //}
  ////}

  ////[HttpPost]
  ////public async Task<ActionResult> ResetMfaConfiguration(Guid mfaConfigurationId, string returnUrl)
  ////{
  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
  ////  if (loginUser == null)
  ////  {
  ////    return BadRequest();
  ////  }

  ////  UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
  ////  if (mfaConfiguration == null)
  ////  {
  ////    return BadRequest("Invalid provider configuration.");
  ////  }
  ////  else
  ////  {
  ////    IMfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);

  ////    // Update the secret key in the existing settings collection

  ////    //mfaConfiguration.Settings
  ////    //  .Where(setting => setting.SettingName == MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY)
  ////    //  .ToList()
  ////    //  .ForEach(setting => setting.SettingValue = OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));

  ////    MfaProviderUserSettings settings = await mfaProvider.GetUserSettings(mfaConfiguration);

  ////    ActionResult response = await mfaProvider.BeginResetUserConfiguration(this, this.Context.Site, loginUser, settings);

  ////    settings.SetSettings(mfaConfiguration);

  ////    await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

  ////    return response;
  ////  }
  ////}

  ////[HttpPost]
  ////public async Task<ActionResult> RemoveMfaConfiguration(Guid mfaConfigurationId, string returnUrl, Boolean refresh)
  ////{
  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
  ////  if (loginUser == null)
  ////  {
  ////    return BadRequest();
  ////  }

  ////  UserMfaProviderConfiguration userMfaProviderConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
  ////  if (userMfaProviderConfiguration != null)
  ////  {
  ////    await this.UserManager.DeleteUserMfaConfiguration(loginUser, userMfaProviderConfiguration);
  ////  }

  ////  if (refresh)
  ////  {
  ////    return View("UserProfile", await BuildUserProfileViewModel(returnUrl));
  ////  }
  ////  else
  ////  {
  ////    return Ok();
  ////  }
  ////}

  ////[HttpPost]
  ////public async Task<ActionResult> Verify(ViewModels.UserProfile viewModel, [FromForm] string oneTimePassword)
  ////{
  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
  ////  if (loginUser == null)
  ////  {
  ////    return BadRequest();
  ////  }

  ////  UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, viewModel.MfaConfigurationId);

  ////  IMfaProvider mfaProvider = this.GetMfaProvider(viewModel.MfaProviderTypeName);

  ////  // debug why verify is not working.
  ////  return await mfaProvider.VerifyResponse(this, this.Context.Site, new UserInput() {  OneTimePassword = oneTimePassword }, await mfaProvider.GetUserSettings(mfaConfiguration));
  ////}

  ////private IMfaProvider GetMfaProvider(string providerTypeName)
  ////{
  ////  return this.MfaProviders
  ////    .Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
  ////    .FirstOrDefault();
  ////}

  // moved to UserProfilePropertyExtensions
  private void Validate(ViewModels.UserProfile viewModel)
  {
    foreach (var item in viewModel.User.Profile.Select((value, index) => new { Property = value, Index = index }))
    {
      if (item.Property.UserProfileProperty.IsRequired && string.IsNullOrEmpty(item.Property.Value))
      {
        if (item.Property.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List)
        {
          // If the property is a list, is required and is not a valid list, user can't select a value.
        }
        else
        {
          ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} is required.");
        }
      }
      else
      {
        switch (item.Property.UserProfileProperty.DataType)
        {
          case UserProfileProperty.DataTypes.Text:
          case UserProfileProperty.DataTypes.Multiline:
            break;

          case UserProfileProperty.DataTypes.Date:
            // Invalid date/datetime inputs should be filtered by the browser and should not hit these errors at all.
            // https://html.spec.whatwg.org/multipage/input.html#date-state-(type=date)
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateOnly.TryParse(item.Property.Value, out _))
            {
              ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a date.");
            }
            break;

          case UserProfileProperty.DataTypes.Datetime:
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateTime.TryParse(item.Property.Value, out _))
            {
              ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a datetime.");
            }
            break;

          case UserProfileProperty.DataTypes.List:
            break;

          case UserProfileProperty.DataTypes.Checkbox:
            break;

          case UserProfileProperty.DataTypes.Integer:
            if (item.Property.UserProfileProperty.IsRequired && !int.TryParse(item.Property.Value, out _))
            {
              ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be an integer.");
            }
            break;
        }

        if (!string.IsNullOrEmpty(item.Property.Value))
        {
          if (item.Property.UserProfileProperty.MaxLength > 0 && item.Property.Value.Length > item.Property.UserProfileProperty.MaxLength)
          {
            ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} no more than {item.Property.UserProfileProperty.MaxLength} characters.");
          }

          if (!string.IsNullOrEmpty(item.Property.UserProfileProperty.ValidationExpression))
          {
            try
            {
              // Wrap the validation expression with ^(?: and )$ to ensure it matches the entire string. This is to make 
              // it consistent with the HTML input element pattern attribute.
              string expression = $"^(?:{item.Property.UserProfileProperty.ValidationExpression})$";
              if (!System.Text.RegularExpressions.Regex.IsMatch(item.Property.Value, expression))
              {
                ModelState.AddModelError<ViewModels.UserProfile>(model => model.User.Profile[item.Index], $"The format of {item.Property.UserProfileProperty.Name} is not valid.");
              }
            }
            catch (Exception ex)
            {
              Logger.LogError(ex, "The validation regular expression for '{property}' is invalid.", item.Property.UserProfileProperty.Name);
            }
          }
        }
      }
    }
  }

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(ViewModels.UserProfile viewModel)
  {
    // user multi-factor authentication settings      
    foreach (IMfaProvider provider in this.MfaProviders)
    {
      MfaProviderSiteSettings settings = await provider.GetSiteSettings(this.Context.Site);

      if (settings.Enabled)
      {
        viewModel.AvailableMfaProviders.Add(new (provider));
      }
    }

    User loginUser = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId());

    foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(loginUser)))
    {
      viewModel.ActiveMfaProviders.Add(new(userMfaConfiguration));
    }

    return viewModel;
  }
  

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(string returnUrl)
  {
    ViewModels.UserProfile viewModel = new()
    {
      User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId()),
      ReturnUrl = returnUrl
    };
    

    if (viewModel.User != null)
    {
      if (viewModel.User.Profile.Where(propertyValue => propertyValue.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List).Any())
      {
        // Populate all lists.
        foreach (UserProfileValue item in viewModel.User.Profile.Where(value => value.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List))
        {
          if (item.UserProfileProperty.ValuesListId != null)
          {
            var list = await this.ListManager.Get(item.UserProfileProperty.ValuesListId.Value);
            if (list != null)
            {
              viewModel.ValuesList.TryAdd(item.UserProfileProperty.Id, list);
            }
          }
        }
      }

      // user multi-factor authentication settings      
      foreach (IMfaProvider provider in this.MfaProviders)
      {
        MfaProviderSiteSettings settings = await provider.GetSiteSettings(this.Context.Site);

        if (settings.Enabled)
        {
          viewModel.AvailableMfaProviders.Add(new(provider));
        }
      }

      foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(viewModel.User)))
      {
        viewModel.ActiveMfaProviders.Add(new(userMfaConfiguration));
      }
    }

    return viewModel;
  }
}



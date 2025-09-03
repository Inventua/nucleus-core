using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Logging;
using Nucleus.ViewFeatures;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class UserProfileController : Controller
{
  private Context Context { get; }
  private ILogger<LoginController> Logger { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private IPageManager PageManager { get; }
  private IListManager ListManager { get; }
  private ISiteManager SiteManager { get; }
  private IEnumerable<MfaProvider> MfaProviders { get; }


  public UserProfileController(Context context, IEnumerable<MfaProvider> mfaProviders, IUserManager userManager, ISessionManager sessionManager, IPageManager pageManager, IListManager listManager, ISiteManager siteManager, ILogger<LoginController> Logger)
  {
    this.Context = context;
    this.MfaProviders = mfaProviders;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
    this.PageManager = pageManager;
    this.ListManager = listManager;
    this.SiteManager = siteManager;
    this.Logger = Logger;
  }

  [HttpGet]
  public async Task<ActionResult> Index(string returnUrl)
  {
    return View("UserProfile", await BuildUserProfileViewModel(returnUrl));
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


  [HttpPost]
  public async Task<ActionResult> AddUserMfaProviderConfiguration(string provider)
  {
    MfaProvider mfaProvider = this.GetMfaProvider(provider);
    if (mfaProvider == null)
    {
      return BadRequest("Invalid provider.");
    }

    User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

    UserMfaProviderConfiguration config = await mfaProvider.CreateConfiguration(this.Context.Site, loginUser);

    await this.UserManager.SaveUserMfaConfiguration(loginUser, config);

    return await mfaProvider.BeginAddConfiguration(this, this.Context.Site, loginUser, config);
  }

  [HttpPost]
  public async Task<ActionResult> ConfirmUserMfaProviderConfiguration([FromForm] string returnUrl, Guid id)
  {
    User loginUser = await this.UserManager.Get(this.Context.Site, HttpContext.User.GetUserId());

    UserMfaProviderConfiguration config = await this.UserManager.GetUserMfaConfiguration(loginUser, id);
    if (config == null)
    {
      return BadRequest("Invalid provider configuration.");
    }
    else
    {
      MfaProvider mfaProvider = this.GetMfaProvider(config.ProviderTypeName);
      return await mfaProvider.BeginCompleteConfiguration(this, this.Context.Site, loginUser, config);
    }
  }

  [HttpPost]
  public async Task<ActionResult> SaveMfaSettings([FromForm] Guid mfaConfigurationId, [FromForm] string oneTimePassword, [FromForm] string returnUrl)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
    if (mfaConfiguration == null)
    {
      return BadRequest("Invalid provider configuration.");
    }
    else
    {
      MfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);

      if (await mfaProvider.VerifyResponse(oneTimePassword, mfaConfiguration))
      {
        mfaConfiguration.Verified = true;
        await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

        //View("UserProfile", await BuildUserProfileViewModel(returnUrl));
        return Ok();
      }
      else
      {
        ModelState.AddModelError("OneTimePassword", "Invalid one time password");
        return BadRequest(ModelState);
      }
    }
  }

  [HttpPost]
  public async Task<ActionResult> ResetMfaConfiguration(Guid mfaConfigurationId, string returnUrl)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration mfaConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
    if (mfaConfiguration == null)
    {
      return BadRequest("Invalid provider configuration.");
    }
    else
    {
      MfaProvider mfaProvider = this.GetMfaProvider(mfaConfiguration.ProviderTypeName);

      // Update the secret key in the existing settings collection
      mfaConfiguration.Settings
        .Where(setting => setting.SettingName == MfaProvider.MfaProviderSettingKeys.MFA_SETTING_ENCRYPTED_SECRET_KEY)
        .ToList()
        .ForEach(setting => setting.SettingValue = OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())));

      await this.UserManager.SaveUserMfaConfiguration(loginUser, mfaConfiguration);

      return await mfaProvider.BeginResetConfiguration(this, this.Context.Site, loginUser, mfaConfiguration); 
    }
  }

  [HttpPost]
  public async Task<ActionResult> RemoveMfaConfiguration(Guid mfaConfigurationId, string returnUrl, Boolean refresh)
  {
    User loginUser = await this.UserManager.Get(User.GetUserId());
    if (loginUser == null)
    {
      return BadRequest();
    }

    UserMfaProviderConfiguration userMfaProviderConfiguration = await this.UserManager.GetUserMfaConfiguration(loginUser, mfaConfigurationId);
    if (userMfaProviderConfiguration != null)
    {
      await this.UserManager.DeleteUserMfaConfiguration(loginUser, userMfaProviderConfiguration);
    }

    if (refresh)
    {
      return View("UserProfile", await BuildUserProfileViewModel(returnUrl));
    }
    else
    {
      return Ok();
    }
  }

  private MfaProvider GetMfaProvider(string providerTypeName)
  {
    return this.MfaProviders
      .Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
      .FirstOrDefault();
  }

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

  private async Task<ViewModels.UserProfile> BuildUserProfileViewModel(string returnUrl)
  {
    ViewModels.UserProfile viewModel = new()
    {
      User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId()),
      ReturnUrl = returnUrl
    };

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

    foreach (MfaProvider provider in this.MfaProviders)
    {
      // TODO! set conditions where it's enabled by admin. Get the list of available mfa providers.
      viewModel.AvailableMfaProviders.Add(new(provider));
    }

    foreach (UserMfaProviderConfiguration userMfaConfiguration in (await this.UserManager.ListUserMfaConfigurations(viewModel.User)))
    {
      viewModel.ActiveMfaProviders.Add(new(userMfaConfiguration));
    }

    return viewModel;
  }
}



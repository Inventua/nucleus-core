using System;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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

  public UserProfileController(Context context, IUserManager userManager, ISessionManager sessionManager, IPageManager pageManager, IListManager listManager, ISiteManager siteManager, ILogger<LoginController> Logger)
  {
    this.Context = context;
    this.Logger = Logger;
    this.UserManager = userManager;
    this.SessionManager = sessionManager;
    this.PageManager = pageManager;
    this.ListManager = listManager;
    this.SiteManager = siteManager;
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
  public async Task<ActionResult> SetupAuthApp(ViewModels.UserProfile viewModel)
  {
    ModelState.Clear();

    return View("_VerifyOtp", await BuildVerifyOtpViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> VerifyOtp(ViewModels.VerifyOtp viewModel, string returnUrl)
  {
    User loginUser = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId());

    if (loginUser == null)
    {
      return BadRequest();
    }

    MultifactorAuthenticationManager mfaManager = new();

    if (mfaManager.VerifyTOTP(loginUser.UserName, viewModel.OneTimePassword, loginUser.Secrets.EncryptedTotpSecretKey, loginUser.Secrets.TotpDigits, loginUser.Secrets.TotpPeriod, MultifactorAuthenticationManager.PREVIOUS_TIME_STEP_DELAY_DEFAULT, MultifactorAuthenticationManager.FUTURE_TIME_STEP_DELAY_DEFAULT))
    {
      return View("UserProfile", new ViewModels.UserProfile()
      {
        User = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId()),
        ReturnUrl = returnUrl
      });
    }
    else
    {
      await Task.Delay(TimeSpan.FromSeconds(10));
      return Json(new { Title = "Login", Message = "Invalid one-time password.", Icon = "alert" });
    }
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
      foreach (var item in viewModel.User.Profile.Where(value => value.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List))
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

    return viewModel;
  }


  private async Task<ViewModels.VerifyOtp> BuildVerifyOtpViewModel(ViewModels.UserProfile inputViewModel)
  {
    ViewModels.VerifyOtp viewModel = new();
    //ViewModels.VerifyOtp viewModel = new();
    User loginUser = await this.UserManager.Get(this.Context.Site, this.ControllerContext.HttpContext.User.GetUserId());
    UserSession session = await this.SessionManager.CreateNew(this.Context.Site, loginUser, false, ControllerContext.HttpContext.Connection.RemoteIpAddress);

    ////// When ready, move to another area/function/class etc where these properties are created (hidden from user) using constants?
    ////loginUser.Secrets.EncryptedTotpSecretKey = String.IsNullOrEmpty(loginUser.Secrets.EncryptedTotpSecretKey) ? OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())) : loginUser.Secrets.EncryptedTotpSecretKey;
    ////loginUser.Secrets.TotpSecretKeyEncryptionAlgorithm = String.IsNullOrEmpty(loginUser.Secrets.TotpSecretKeyEncryptionAlgorithm) ? "SHA1" : loginUser.Secrets.TotpSecretKeyEncryptionAlgorithm;
    ////loginUser.Secrets.TotpDigits = (loginUser.Secrets.TotpDigits != 6 || loginUser.Secrets.TotpDigits != 8) ? 6 : loginUser.Secrets.TotpDigits;
    ////loginUser.Secrets.TotpPeriod = (loginUser.Secrets.TotpPeriod != 30 || loginUser.Secrets.TotpDigits != 60) ? 30 : loginUser.Secrets.TotpPeriod;

    viewModel.Controller = "UserProfile";

    viewModel.ReturnUrl = inputViewModel.ReturnUrl;
    viewModel.Message = "";
    viewModel.SessionId = session.Id;


    MultifactorAuthenticationManager mfaManager = new();

    // TODO! When ready, move to another area/function/class etc where these properties are created (hidden from user) using constants?
    string encryptedTotpSecretKey = String.IsNullOrEmpty(loginUser.Secrets.EncryptedTotpSecretKey) ? OtpNet.Base32Encoding.ToString(System.Text.Encoding.UTF8.GetBytes(Guid.NewGuid().ToString())) : loginUser.Secrets.EncryptedTotpSecretKey;
    string totpSecretKeyEncryptionAlgorithm = String.IsNullOrEmpty(loginUser.Secrets.TotpSecretKeyEncryptionAlgorithm) ? "SHA1" : loginUser.Secrets.TotpSecretKeyEncryptionAlgorithm;
    int totpDigits = (loginUser.Secrets.TotpDigits != 6 || loginUser.Secrets.TotpDigits != 8) ? 6 : loginUser.Secrets.TotpDigits;
    int totpPeriod = (loginUser.Secrets.TotpPeriod != 30 || loginUser.Secrets.TotpDigits != 60) ? 30 : loginUser.Secrets.TotpPeriod;

    viewModel.QrCodeAsSvg = mfaManager.GenerateUserMFAQRCodeSetup(this.Context.Site.Name, loginUser.UserName, encryptedTotpSecretKey, totpSecretKeyEncryptionAlgorithm, totpDigits, totpPeriod);

    //viewModel.QrCodeAsSvg = mfaManager.GenerateUserMFAQRCodeSetup(this.Context.Site.Name, loginUser);

    return viewModel;
  }
}



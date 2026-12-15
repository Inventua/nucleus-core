using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Extensions;
using Nucleus.ViewFeatures;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Nucleus.Modules.Account.Controllers;

[Extension("Account")]
public class SignupController : Controller
{
  private Context Context { get; }
  private ILogger<LoginController> Logger { get; }
  private IUserManager UserManager { get; }
  private ISessionManager SessionManager { get; }
  private IHttpClientFactory HttpClientFactory { get; }
  private IListManager ListManager { get; }
  private ISiteManager SiteManager { get; }

  public SignupController(Context context, ILogger<LoginController> Logger, IUserManager userManager, IHttpClientFactory httpClientFactory, ISessionManager sessionManager, IListManager listManager, ISiteManager siteManager)
  {
    this.Context = context;
    this.Logger = Logger;
    this.UserManager = userManager;
    this.HttpClientFactory = httpClientFactory;
    this.SessionManager = sessionManager;
    this.ListManager = listManager;
    this.SiteManager = siteManager;
  }

  [HttpGet]
  public async Task<ActionResult> Index(string returnUrl)
  {
    if (this.Context.Site.GetPrimarySite().UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.SignupAllowed))
    {
      return View("Signup", await BuildViewModel(returnUrl));
    }
    else
    {
      return Forbid();
    }
  }

  [HttpPost]
  public async Task<ActionResult> Signup(ViewModels.Signup viewModel)
  {
    if (this.Context.Site.Disabled)
    {
      return BadRequest();
    }

    if (!this.Context.Site.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.SignupAllowed))
    {
      return BadRequest();
    }


    this.ControllerContext.ModelState.Remove($"{nameof(ViewModels.Signup.User)}.{nameof(ViewModels.Signup.User.UserName)}");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.Signup.User)}.{nameof(ViewModels.Signup.User.Profile)}");

    Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState = await this.UserManager.ValidatePasswordComplexity(nameof(viewModel.NewPassword), viewModel.NewPassword);
    
    if (viewModel.ConfirmPassword != viewModel.NewPassword)
    {
      modelState.AddModelError<ViewModels.Signup>(model => model.ConfirmPassword, "Your new password and confirm password values do not match.");
    }

    if (!modelState.IsValid)
    {      
      // collate to ModelState to return all errors in one response.
      foreach (System.Collections.Generic.KeyValuePair<string, ModelStateEntry> error in modelState)
      {
        this.ModelState.AddModelError(error.Key, error.Value.Errors.FirstOrDefault()?.ErrorMessage ?? "An unspecified error occurred.");
      }
    }

    // repopulate user profile properties from the database.
    foreach (UserProfileValue profileValue in viewModel.User.Profile)
    {
      profileValue.UserProfileProperty = await this.SiteManager.GetUserProfileProperty(profileValue.UserProfileProperty.Id);
    }

    viewModel.Validate(this.ModelState, this.Logger);

    if (!this.ModelState.IsValid)
    {
      return BadRequest(this.ModelState);
    }

    Models.SignupSettings settings = new();
    settings.ReadSettings(this.Context.Module);

    if (settings.RecaptchaEnabled)
    {
      try
      {
        GoogleRecaptchaHandler googleRecaptcha = new(
          this.HttpClientFactory,
          this.Logger,
          settings.GetSecretKey(this.Context.Site),
          settings.RecaptchaAction,
          settings.RecaptchaScoreThreshold,
          this.HttpContext.Connection.RemoteIpAddress.ToString()
        );

        Models.SiteVerifyResponseToken responseToken = await googleRecaptcha.VerifyToken(viewModel.RecaptchaVerificationToken);

        if (!responseToken.Success)
        {
          return Forbid();  // returns to the home page
        }
        else if (responseToken.Score < settings.RecaptchaScoreThreshold)
        {
          this.Logger.LogWarning("Signup from suspected robot, score: '{score}'. Message ignored.", responseToken?.Score);
          return Forbid();  // returns to the home page
        }
      }
      catch (Exception ex)
      {
        this.Logger?.LogError(ex, "Verify token.");
        return Forbid();
      }
    }

    try
    {
      User newUser = await this.UserManager.CreateNew(this.Context.Site);

      newUser.UserName = viewModel.User.UserName;
      newUser.Profile = viewModel.User.Profile;
      newUser.Secrets = new();
      newUser.Secrets.SetPassword(viewModel.NewPassword);

      if (!newUser.Verified)
      {
        await this.UserManager.SetVerificationToken(newUser);
      }

      await this.UserManager.Save(this.Context.Site, newUser);

      if (!Url.IsLocalUrl(viewModel.ReturnUrl)) viewModel.ReturnUrl = "";

      if (newUser.Approved && newUser.Verified)
      {
        UserSession session = await this.SessionManager.CreateNew(this.Context.Site, newUser, false, ControllerContext.HttpContext.Connection.RemoteIpAddress);
        await this.SessionManager.SignIn(session, HttpContext, viewModel.ReturnUrl);
      }

      string location = String.IsNullOrEmpty(viewModel.ReturnUrl) ? Url.Content("~/") : viewModel.ReturnUrl;
      return ControllerContext.HttpContext.NucleusRedirect(location);
    }
    catch (Exception ex)
    {
      if (ex.Message.Contains("Please enter a unique name", StringComparison.OrdinalIgnoreCase) || ex.InnerException?.Message.Contains("unique constraint failed", StringComparison.OrdinalIgnoreCase) == true)
      {
        this.ModelState.AddModelError<ViewModels.Signup>(model => model.User.UserName, "User name is already in use.");
        return BadRequest(this.ModelState);
      }
      else
      {
        throw;
      }
    }
  }
  
  private async Task<ViewModels.Signup> BuildViewModel(string returnUrl)
  {
    if (!Url.IsLocalUrl(returnUrl)) returnUrl = "";

    ViewModels.Signup viewModel = new()
    {
      ShowForm = true,
      ReturnUrl = returnUrl,
      User = await this.UserManager.CreateNew(this.Context.Site)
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

    viewModel.ReadSettings(this.Context.Module);

    return viewModel;
  }
}

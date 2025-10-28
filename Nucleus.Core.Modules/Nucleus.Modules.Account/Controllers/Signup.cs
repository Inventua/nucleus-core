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
    this.ControllerContext.ModelState.Remove($"{nameof(ViewModels.Signup.User)}.{nameof(ViewModels.Signup.User.UserName)}");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.Signup.User)}.{nameof(ViewModels.Signup.User.Profile)}");

    Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState = await this.UserManager.ValidatePasswordComplexity(nameof(viewModel.NewPassword), viewModel.NewPassword);
    
    if (viewModel.ConfirmPassword != viewModel.NewPassword)
    {
      modelState.AddModelError<ViewModels.Signup>(model => model.ConfirmPassword, "Your new password and confirm password values do not match.");
    }

    if (!modelState.IsValid)
    {
      //return BadRequest(modelState);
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
      //ControllerContext.HttpContext.Response.Headers.Add("X-Location", location);
      //return StatusCode((int)System.Net.HttpStatusCode.Found);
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

  private async Task Validate(ViewModels.Signup viewModel)
  {

    // repopulate user profile properties from the database.
    foreach (UserProfileValue profileValue in viewModel.User.Profile)
    {
      profileValue.UserProfileProperty = await this.SiteManager.GetUserProfileProperty(profileValue.UserProfileProperty.Id);
    }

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
          ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} is required.");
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
              ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a date.");
            }
            break;

          case UserProfileProperty.DataTypes.Datetime:
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateTime.TryParse(item.Property.Value, out _))
            {
              ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be a datetime.");
            }
            break;

          case UserProfileProperty.DataTypes.List:
            break;

          case UserProfileProperty.DataTypes.Checkbox:
            break;

          case UserProfileProperty.DataTypes.Integer:
            if (item.Property.UserProfileProperty.IsRequired && !int.TryParse(item.Property.Value, out _))
            {
              ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} must be an integer.");
            }
            break;
        }

        if (!string.IsNullOrEmpty(item.Property.Value))
        {
          if (item.Property.UserProfileProperty.MaxLength > 0 && item.Property.Value.Length > item.Property.UserProfileProperty.MaxLength)
          {
            ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index], $"{item.Property.UserProfileProperty.Name} no more than {item.Property.UserProfileProperty.MaxLength} characters.");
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
                ModelState.AddModelError<ViewModels.Signup>(model => model.User.Profile[item.Index], $"The format of {item.Property.UserProfileProperty.Name} is not valid.");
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

  private async Task<ViewModels.Signup> BuildViewModel(string returnUrl)
  {
    if (!Url.IsLocalUrl(returnUrl)) returnUrl = "";

    //return new ViewModels.Signup()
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

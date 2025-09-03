////using System;
////using System.Collections.Generic;
////using System.Linq;
////using System.Threading.Tasks;
////using Microsoft.AspNetCore.Mvc;
////using Microsoft.AspNetCore.Mvc.ModelBinding;
////using Microsoft.Extensions.Logging;
////using Nucleus.Abstractions;
////using Nucleus.Abstractions.Authentication;
////using Nucleus.Abstractions.Managers;
////using Nucleus.Abstractions.Models;
////using Nucleus.Extensions.Authorization;
////using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;
////using Nucleus.ViewFeatures;

////namespace Nucleus.Modules.Account.MfaProviders.AuthenticatorApp;

////[Extension("Account")]
////public class AuthenticatorAppController : Controller
////{
////  private Context Context { get; }
////  private ILogger<AuthenticatorAppController> Logger { get; }
////  private IUserManager UserManager { get; }
////  private ISessionManager SessionManager { get; }
////  private IEnumerable<MfaProvider> MfaProviders { get; }

////  public AuthenticatorAppController(Context context, IUserManager userManager, ISessionManager sessionManager, IEnumerable<MfaProvider> mfaProviders, ILogger<AuthenticatorAppController> logger)
////  {
////    this.Context = context;
////    this.UserManager = userManager;
////    this.SessionManager = sessionManager;
////    this.MfaProviders = mfaProviders;
////    this.Logger = logger;
////  }

////  //public const int PREVIOUS_TIME_STEP_DELAY_DEFAULT = 1;
////  //public const int FUTURE_TIME_STEP_DELAY_DEFAULT = 1;

////  ////[HttpPost]
////  ////public async Task<ActionResult> Index()
////  ////{
    
////  ////  User loginUser = await this.UserManager.Get(User.GetUserId());
////  ////  if (loginUser == null)
////  ////  {
////  ////    return BadRequest();
////  ////  }

////  ////  return await GetMfaProvider().Setup(this, this.Context.Site, loginUser);

    
////  ////  ////return View("MfaProviders/AuthenticatorApp/Views/Settings.cshtml", BuildSettingsViewModel(returnUrl, loginUser));
////  ////}


////  ////[HttpPost]
////  ////public async Task<ActionResult> Verify([FromForm] Guid sessionId, [FromForm] string oneTimePassword, [FromForm] string returnUrl)
////  ////{
////  ////  UserSession session = await this.SessionManager.Get(sessionId);
////  ////  if (session == null)
////  ////  {
////  ////    return BadRequest();
////  ////  }

////  ////  User loginUser = await this.UserManager.Get(session.UserId);
////  ////  if (loginUser == null)
////  ////  {
////  ////    return BadRequest();
////  ////  }

////  ////  //if (VerifyTOTP(loginUser.UserName, viewModel.OneTimePassword, loginUser.Secrets.EncryptedTotpSecretKey, loginUser.Secrets.TotpDigits, loginUser.Secrets.TotpPeriod, PREVIOUS_TIME_STEP_DELAY_DEFAULT, FUTURE_TIME_STEP_DELAY_DEFAULT))
////  ////  if (await this.GetMfaProvider().Verify(loginUser, oneTimePassword))
////  ////  {
////  ////    this.Logger.LogInformation("User '{userName}' one-time password verified. ", loginUser.UserName);
////  ////    await this.SessionManager.SignIn(session, HttpContext, returnUrl);

////  ////    string location = String.IsNullOrEmpty(returnUrl) ? Url.Content("~/").ToString() : Url.Content(returnUrl);

////  ////    return ControllerContext.HttpContext.NucleusRedirect(location);
////  ////  }
////  ////  else
////  ////  {
////  ////    this.Logger.LogWarning("User '{userName}' one-time password '{otp}' invalid.", loginUser.UserName, oneTimePassword);
////  ////    await Task.Delay(TimeSpan.FromSeconds(10));
////  ////    return Json(new { Title = "Login", Message = "Invalid one-time password.", Icon = "alert" });
////  ////  }

////  ////}

////  [HttpPost]
////  public async Task<ActionResult> SaveSettings(ViewModels.AuthenticatorAppSettings viewModel, [FromForm] string oneTimePassword, [FromForm] string returnUrl)
////  {
////    User loginUser = await this.UserManager.Get(User.GetUserId());
////    if (loginUser == null)
////    {
////      return BadRequest();
////    }

////    if (await this.GetMfaProvider().Verify(loginUser, oneTimePassword, viewModel.MfaProviderId))
////    {
////      // verified 
////      //userMfaProviderConfiguration.Verified = true;

////      //// Save to the database
////      //await this.SaveUserMfaProviderConfiguration(loginUser, userMfaProviderConfiguration);

////      // redirect to return url or home page
////      string validatedReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : "";

////      string location = String.IsNullOrEmpty(validatedReturnUrl) ? Url.Content("~/").ToString() : Url.Content(validatedReturnUrl);
////      return ControllerContext.HttpContext.NucleusRedirect(location);
////    }
////    else
////    {
////      ModelState.AddModelError<ViewModels.AuthenticatorAppSettings>(model => model.OneTimePassword, "Invalid one time password");
////      return BadRequest(ModelState);
////    }
////  }

////  private MfaProvider GetMfaProvider()
////  {
////    return this.MfaProviders.Where(provider => provider.GetType().ShorTypeName().Equals(typeof(MfaProviders.AuthenticatorApp.AuthenticatorAppMfaProvider).FullName)).FirstOrDefault();
////  }

////  private async Task SaveUserMfaProviderConfiguration(User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
////  {
////    await this.UserManager.SaveUserMfaConfiguration(user, userMfaProviderConfiguration);
////  }

////}


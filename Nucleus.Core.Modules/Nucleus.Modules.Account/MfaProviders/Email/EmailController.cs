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
////using Nucleus.Extensions;
////using Nucleus.Extensions.Authorization;
////using Nucleus.Modules.Account.MfaProviders.AuthenticatorApp.ViewModels;
////using Nucleus.ViewFeatures;

////namespace Nucleus.Modules.Account.MfaProviders.Email;

////[Extension("Account")]
////public class EmailController : Controller
////{
////  private Context Context { get; }
////  private ILogger<EmailController> Logger { get; }
////  private IUserManager UserManager { get; }
////  private ISessionManager SessionManager { get; }
////  private IEnumerable<MfaProvider> MfaProviders { get; }

////  public EmailController(Context context, IUserManager userManager, ISessionManager sessionManager, IEnumerable<MfaProvider> mfaProviders, ILogger<EmailController> logger)
////  {
////    this.Context = context;
////    this.UserManager = userManager;
////    this.SessionManager = sessionManager;
////    this.MfaProviders = mfaProviders;
////    this.Logger = logger;
////  }



////  [HttpPost]
////  public async Task<ActionResult> SaveSettings(ViewModels.EmailSettings viewModel, [FromForm] string oneTimePassword, [FromForm] string returnUrl)
////  {
////    User loginUser = await this.UserManager.Get(User.GetUserId());
////    if (loginUser == null)
////    {
////      return BadRequest();
////    }

////    if (await this.GetMfaProvider().Verify(loginUser, oneTimePassword, viewModel.MfaProviderId))
////    {
////      // redirect to return url or home page
////      string validatedReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : "";

////      string location = String.IsNullOrEmpty(validatedReturnUrl) ? Url.Content("~/").ToString() : Url.Content(validatedReturnUrl);
////      return ControllerContext.HttpContext.NucleusRedirect(location);
////    }
////    else
////    {
////      ModelState.AddModelError<ViewModels.EmailSettings>(model => model.OneTimePassword, "Invalid one time password");
////      return BadRequest(ModelState);
////    }
////  }

////  private MfaProvider GetMfaProvider()
////  {
////    return this.MfaProviders.Where(provider => provider.GetType().ShortTypeName().Equals(typeof(MfaProviders.AuthenticatorApp.AuthenticatorAppMfaProvider).FullName)).FirstOrDefault();
////  }

////  private async Task SaveUserMfaProviderConfiguration(User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
////  {
////    await this.UserManager.SaveUserMfaConfiguration(user, userMfaProviderConfiguration);
////  }

////}


using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.ComponentModel;
using Microsoft.AspNetCore.Identity;
using OtpNet;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Authentication;


namespace Nucleus.Modules.Account.MfaProviders.Email;

[DisplayName("Email Verification")]
[Description("Add an additional layer of security by leveraging multi-factor authentication via email.")]
public class EmailMfaProvider : MfaProvider
{
  public override Task<UserMfaProviderConfiguration> CreateConfiguration(Site site, User user)
  {
    throw new NotImplementedException();
  }

  public override Task<ActionResult> BeginAddConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration) 
  {
    return (Task<ActionResult>)Task.CompletedTask;
  }

  public override Task<ActionResult> BeginCompleteConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    return (Task<ActionResult>)Task.CompletedTask;
  }

  public override Task<ActionResult> BeginResetConfiguration(Controller controller, Site site, User user, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    return (Task<ActionResult>)Task.CompletedTask;
  }

  public override Task<ActionResult> BeginChallenge(Controller controller, string returnUrl, Guid sessionId)
  {
    return Task.FromResult<ActionResult>
    (
      controller.View("MfaProviders/Email/Views/Challenge.cshtml",
        new ViewModels.EmailChallenge
        {
          SessionId = sessionId,
          ReturnUrl = returnUrl
        })
    );
  }

  public override Task<Boolean> VerifyResponse(string oneTimePassword, UserMfaProviderConfiguration userMfaProviderConfiguration)
  {
    //throw new NotImplementedException();
    return Task.FromResult<Boolean>(true);
  }
}

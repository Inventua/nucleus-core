using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Managers;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System;
using Nucleus.Extensions;

namespace Nucleus.Modules.Account.MfaProviders.Controllers;

[Extension("Account")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class MfaProviderController : Controller
{
  private Context Context { get; }
  private ISiteManager SiteManager { get; }
  private IEnumerable<MfaProvider> MfaProviders { get; }

  public MfaProviderController(Context Context, ISiteManager siteManager, IEnumerable<MfaProvider> mfaProviders)
  {
    this.Context = Context;
    this.SiteManager = siteManager;
    this.MfaProviders = mfaProviders;
  }

  [HttpGet]
  public ActionResult Settings()
  {
    return View("MfaProviderSettings", BuildSettingsViewModel(null));
  }

  [HttpPost]
  public ActionResult Settings(ViewModels.Settings viewModel)
  {
    return View("MfaProviderSettings", BuildSettingsViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SaveSettings(ViewModels.Settings viewModel)
  {
    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    viewModel.ProviderSettings.SetSettings(this.Context.Site);

    await this.SiteManager.Save(this.Context.Site);

    return Ok();
  }


  private ViewModels.Settings BuildSettingsViewModel(ViewModels.Settings viewModel)
  {
    if (viewModel == null)
    {
      viewModel ??= new()
      {
        ProviderSettings = new()
      };
    }

    // Get the provider settings 
    if (viewModel.ProviderSettings == null || viewModel?.ProviderSettings.GetType() == typeof(Models.MfaProviderSettings))
    {
      if (String.IsNullOrEmpty(viewModel.MfaProviderTypeName))
      {
        viewModel.MfaProviderTypeName = Models.MfaProviderSettings.GetMfaProviderTypeName(this.Context.Site);
      }
      viewModel.MfaProvider = this.GetMfaProvider(viewModel.MfaProviderTypeName);
      viewModel.ProviderSettings?.GetSettings(this.Context.Site);
    }
    else
    {
      viewModel.MfaProvider = this.GetMfaProvider(viewModel.MfaProviderTypeName);
    }

    //viewModel.ProviderSettings = viewModel.ProviderSettings?.GetSettings(this.Context.Site);

    viewModel.AvailableMfaProviders = this.MfaProviders
      .Select(provider => new ViewModels.Settings.AvailableMfaProvider()
      {
        Name = GetFriendlyName(provider.GetType()),
        TypeName = provider.GetType().FullName
      });
    
    return viewModel;
  }

  private static string GetFriendlyName(System.Type type)
  {
    System.ComponentModel.DisplayNameAttribute displayNameAttribute = type.GetCustomAttributes<System.ComponentModel.DisplayNameAttribute>(false)
      .FirstOrDefault();

    if (displayNameAttribute == null)
    {
      return $"{type.FullName}";
    }
    else
    {
      return displayNameAttribute.DisplayName;
    }
  }

  private MfaProvider GetMfaProvider(string providerTypeName)
  {
    return this.MfaProviders
      .Where(provider => provider.GetType().FullName.Equals(providerTypeName))
      //.Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
      .FirstOrDefault();
  }

}

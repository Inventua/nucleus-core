using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.ViewModels;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.Controllers;

/// <summary>
/// Controller used to display the control panel extension (user interface) for managing MFA providers site settings. 
/// </summary>
[Extension("Account")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class MultiFactorAuthenticationSiteSettingsController : Controller
{
  private Context Context { get; }
  private ISiteManager SiteManager { get; }
  private IEnumerable<IMfaProvider> MfaProviders { get; }

  public MultiFactorAuthenticationSiteSettingsController(Context Context, ISiteManager siteManager, IEnumerable<IMfaProvider> mfaProviders)
  {
    this.Context = Context;
    this.SiteManager = siteManager;
    this.MfaProviders = mfaProviders;
  }

  /// <summary>
  /// Display the Mfa provider site settings control panel extension (page).
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Settings()
  {
    return View("MfaSiteSettings", await BuildSettingsViewModel(null));
  }

  /// <summary>
  /// Update the Mfa provider site settings control panel extension (page) after the user has changed a setting. 
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> Settings(MultifactorAuthenticationSiteSettings viewModel)
  {
    return View("MfaSiteSettings", await BuildSettingsViewModel(viewModel));
  }

  /// <summary>
  /// Display a Mfa provider's site settings editor (modal) for the specified Mfa provider. This page is used to edit the settings for a 
  /// specific Mfa provider.
  /// </summary>
  /// <param name="id"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> EditProviderSettings(string id)
  {
    ViewModels.MultifactorAuthenticationSiteSettings viewModel = await BuildSettingsViewModel(null);

    viewModel.MfaProvider = this.GetMfaProvider(id);
    viewModel.ProviderSettings = await viewModel.MfaProvider?.GetSiteSettings(this.Context.Site);
    viewModel.SettingsClassType = viewModel.ProviderSettings?.GetType().ShortTypeName();
    //viewModel.ProviderSettings?.GetSettings(this.Context.Site);

    return View("_MfaSiteSettingsEditor", viewModel);
  }

  /// <summary>
  /// Save the site settings for a Mfa provider.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SaveSettings(MultifactorAuthenticationSiteSettings viewModel)
  {
    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    viewModel.ProviderSettings.SetSettings(this.Context.Site);

    await this.SiteManager.Save(this.Context.Site);

    return View("MfaSiteSettings", await BuildSettingsViewModel(null));
    //return Ok();
  }

  /// <summary>
  /// Create and populate the view model for the Mfa provider site settings control panel extension (page). 
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  /// <remarks>
  /// The viewModel parameter is used to preserve the state of the settings page when it is re-rendered after a POSt. The value can be NULL 
  /// when the user first navigates to the settings page.
  /// </remarks>
  private async Task<MultifactorAuthenticationSiteSettings> BuildSettingsViewModel(MultifactorAuthenticationSiteSettings viewModel)
  {
    if (viewModel == null)
    {
      viewModel ??= new();
    }

    viewModel.AvailableMfaProviders = this.MfaProviders
      .Select(provider => new MultifactorAuthenticationSiteSettings.AvailableMfaProvider()
      {
        Name = provider.GetType().GetFriendlyName(),
        TypeName = provider.GetType().ShortTypeName()
      }).ToList();

    foreach (MultifactorAuthenticationSiteSettings.AvailableMfaProvider availableProvider in viewModel.AvailableMfaProviders)
    {
      IMfaProvider provider = GetMfaProvider(availableProvider.TypeName);
      MfaProviderSiteSettings settings = await provider?.GetSiteSettings(this.Context.Site);

      availableProvider.Enabled = settings?.Enabled ?? false;
      availableProvider.Enforced = settings?.Enforced ?? false;
    } 

    return viewModel;
  }

  /// <summary>
  /// Return the Mfa provider with the specified type name. 
  /// </summary>
  /// <param name="providerTypeName"></param>
  /// <returns></returns>
  /// <remarks>
  /// This method can return null if a provider with the specified type name is not found. 
  /// </remarks>
  private IMfaProvider GetMfaProvider(string providerTypeName)
  {
    return this.MfaProviders
      .Where(provider => provider.GetType().ShortTypeName().Equals(providerTypeName))
      .FirstOrDefault();
  }
}

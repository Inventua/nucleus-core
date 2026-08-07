using DocumentFormat.OpenXml.Office2010.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Authentication;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Modules.Account.ViewModels;
using System;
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
    return View("MfaSiteSettings", await BuildManageSettingsViewModel(null));
  }

  /// <summary>
  /// Update the Mfa provider site settings control panel extension (page) after the user has changed a setting. 
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> Settings(ManageMfaSiteSettings viewModel)
  {
    return View("MfaSiteSettings", await BuildManageSettingsViewModel(viewModel));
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
    IMfaProvider mfaProvider = this.GetMfaProvider(id);

    ViewModels.EditMfaProviderSiteSettings viewModel = await BuildEditSettingsViewModel(null, mfaProvider);

    return View("_MfaProviderSiteSettingsEditor", viewModel);
  }
   
  /// <summary>
  /// Save site settings for a specific Mfa provider.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SaveProviderSettings(EditMfaProviderSiteSettings viewModel)
  {
    // ProviderSettings property is a complex type that is not automatically validated by the model binder.
    if (!TryValidateModel(viewModel.ProviderSettings, nameof(viewModel.ProviderSettings)))
    {
      return BadRequest(ModelState);
    }

    viewModel.ProviderSettings.SetSettings(this.Context.Site);
    await this.SiteManager.Save(this.Context.Site);

    return View("MfaSiteSettings", await BuildManageSettingsViewModel(null));
  }

  /// <summary>
  /// Save Mfa provider site settings.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> SaveSettings(ManageMfaSiteSettings viewModel)
  {
    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    this.Context.Site.MultifactorAuthenticationPolicy = viewModel.SiteMultifactorAuthenticationPolicy;

    await this.SiteManager.Save(this.Context.Site);

    return View("MfaSiteSettings", await BuildManageSettingsViewModel(null));
  }

  private async Task<ManageMfaSiteSettings> BuildManageSettingsViewModel(ManageMfaSiteSettings viewModel)
  {

    if (viewModel == null)
    {
      viewModel ??= new();
    }

    viewModel.SiteMultifactorAuthenticationPolicy = this.Context.Site.MultifactorAuthenticationPolicy;

    viewModel.AvailableMfaProviders = this.MfaProviders
      .Select(provider => new ManageMfaSiteSettings.AvailableMfaProvider()
      {
        Name = provider.GetType().GetFriendlyName(),
        TypeName = provider.GetType().ShortTypeName()
      }).ToList();

    foreach (ManageMfaSiteSettings.AvailableMfaProvider availableProvider in viewModel.AvailableMfaProviders)
    {
      IMfaProvider provider = GetMfaProvider(availableProvider.TypeName);
      MfaProviderSiteSettings settings = await provider?.GetSiteSettings(this.Context.Site);

      availableProvider.Enabled = settings?.Enabled ?? false;
      availableProvider.Enforced = settings?.Enforced ?? false;
    }

    return viewModel;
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
  private async Task<EditMfaProviderSiteSettings> BuildEditSettingsViewModel(EditMfaProviderSiteSettings viewModel, IMfaProvider mfaProvider)
  {
    if (viewModel == null)
    {
      viewModel ??= new();
    }

    viewModel.MfaProvider = mfaProvider;
    viewModel.ProviderSettings = await mfaProvider?.GetSiteSettings(this.Context.Site);
    viewModel.SettingsClassType = viewModel.ProviderSettings?.GetType().ShortTypeName();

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

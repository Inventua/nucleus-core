using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class SitesController : Controller
{
  private IWebHostEnvironment WebHostEnvironment { get; }

  private ILogger<SitesController> Logger { get; }
  private ISiteManager SiteManager { get; }
  private ISiteGroupManager SiteGroupManager { get; }

  private IRoleManager RoleManager { get; }
  private IPageManager PageManager { get; }
  private IMailTemplateManager MailTemplateManager { get; }

  private IFileSystemManager FileSystemManager { get; }
  private Context Context { get; }
  private ILayoutManager LayoutManager { get; }
  private IContainerManager ContainerManager { get; }

  private IListManager ListManager { get; }

  public SitesController(IWebHostEnvironment webHostEnvironment, Context context, ILogger<SitesController> logger, ISiteManager siteManager, ISiteGroupManager siteGroupManager, IPageManager pageManager, IMailTemplateManager mailTemplateManager, IRoleManager roleManager, ILayoutManager layoutManager, IContainerManager containerManager, IFileSystemManager fileSystemManager, IListManager listManager)
  {
    this.WebHostEnvironment = webHostEnvironment;
    this.Context = context;

    this.Logger = logger;
    this.SiteManager = siteManager;
    this.SiteGroupManager = siteGroupManager;
    this.PageManager = pageManager;
    this.MailTemplateManager = mailTemplateManager;

    this.RoleManager = roleManager;
    this.LayoutManager = layoutManager;
    this.ContainerManager = containerManager;
    this.FileSystemManager = fileSystemManager;

    this.ListManager = listManager;
  }

  /// <summary>
  /// Display the site editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel());
  }

  /// <summary>
  /// Display the Site editor for the "current" site
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> EditCurrentSite()
  {
    ViewModels.SiteEditor viewModel;

    viewModel = await BuildViewModel(this.Context.Site, true);

    return View("Editor", viewModel);
  }

  /// <summary>
  /// Display the layout selector
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.PAGE_EDIT_POLICY)]
  public async Task<ActionResult> LayoutSelector(ViewModels.SiteEditor viewModel)
  {
    return View("_LayoutSelector", await Shared.LayoutSelector.BuildLayoutSelectorViewModel(this.WebHostEnvironment, this.LayoutManager, viewModel.Site.DefaultLayoutDefinition?.Id));
  }

  /// <summary>
  /// Display the container selector
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.PAGE_EDIT_POLICY)]
  public async Task<ActionResult> ContainerSelector(ViewModels.SiteEditor viewModel)
  {
    return View("_ContainerSelector", await Shared.LayoutSelector.BuildContainerSelectorViewModel(this.WebHostEnvironment, this.ContainerManager, viewModel.Site.DefaultContainerDefinition?.Id));
  }

  /// <summary>
  /// Display the Site editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> Editor(Guid id)
  {
    ViewModels.SiteEditor viewModel;

    viewModel = await BuildViewModel(await this.SiteManager.Get(id), false);

    return View("Editor", viewModel);
  }

  [HttpGet]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> AddSite()
  {
    return View("Editor", await BuildViewModel(new Site()
    {
      AdministratorsRole = new() { Name = "Administrators" },
      RegisteredUsersRole = new() { Name = "Registered Users" },
      AllUsersRole = new() { Name = "All Users" },
      AnonymousUsersRole = new() { Name = "Anonymous Users" }
    }, false));
  }


  [HttpGet]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> AddSiteFromTemplate(string templateName)
  {
    using Stream templateFile = System.IO.File.OpenRead(System.IO.Path.Combine(TemplatesFolder().FullName, templateName));

    Nucleus.Abstractions.Models.Export.SiteTemplate template = await this.SiteManager.ParseTemplate(templateFile);

    Site site = template.Site;

    // remove unwanted values
    site.Id = Guid.Empty;       // this is important, it triggers "new site" UI behavior
    site.Name = "";
    site.HomeDirectory = "";

    ViewModels.SiteEditor viewModel = await BuildViewModel(site, false);

    // save parsed template (with Guids generated) so that the Guids stay the same when we build the site
    viewModel.SelectedTemplate = await this.SiteManager.SaveTemplateTempFile(template);

    return View("Editor", viewModel);
  }

  [HttpGet]
  public async Task<ActionResult> GetChildPages(Guid id)
  {
    Page page = await this.PageManager.Get(id);
    Site site = await this.SiteManager.Get(page.SiteId);

    ViewModels.PageIndexPartial viewModel = new()
    {
      FromPage = page,

      Pages = await this.PageManager.GetAdminMenu
        (
          site,
          page,
          ControllerContext.HttpContext.User,
          1
        )
    };

    return View("PageMenu", viewModel);
  }

  [HttpGet]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> ExportSite(Guid siteId)
  {
    Site site = await this.SiteManager.Get(siteId);
    System.IO.Stream export = await this.SiteManager.Export(site);
    return File(export, "text/xml", $"site-{site.Name}.xml");
  }

  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> DisableSite(ViewModels.SiteEditor viewModel)
  {
    await this.SiteManager.Disable(viewModel.Site);
    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> EnableSite(ViewModels.SiteEditor viewModel)
  {
    await this.SiteManager.Enable(viewModel.Site);
    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  [Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
  public async Task<ActionResult> DeleteSite(ViewModels.SiteEditor viewModel)
  {
    await this.SiteManager.Delete(viewModel.Site);
    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> AddAlias(ViewModels.SiteEditor viewModel)
  {
    viewModel = await BuildViewModel(viewModel);
    viewModel.Alias = new();

    return View("AliasEditor", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> EditAlias(ViewModels.SiteEditor viewModel, Guid id)
  {
    viewModel = await BuildViewModel(viewModel);
    viewModel.Alias = await this.SiteManager.GetAlias(id);

    return View("AliasEditor", viewModel);
  }


  [HttpPost]
  public async Task<ActionResult> SaveAlias(ViewModels.SiteEditor viewModel)
  {
    ModelState.Remove<ViewModels.SiteEditor>(model => model.Site.Name);

    // if the user included "http://" or "https://" in the alias, remove it.
    if (viewModel.Alias.Alias.Contains(Uri.SchemeDelimiter))
    {
      viewModel.Alias.Alias = viewModel.Alias.Alias.Substring(viewModel.Alias.Alias.IndexOf(Uri.SchemeDelimiter) + Uri.SchemeDelimiter.Length);
    }

    if (!System.Uri.TryCreate($"https://{viewModel.Alias.Alias}", UriKind.Absolute, out _))
    {
      ModelState.AddModelError<ViewModels.SiteEditor>(model => model.Alias.Alias, "The site alias is not valid.");
      return BadRequest(ModelState);
    }

    await this.SiteManager.SaveAlias(viewModel.Site, viewModel.Alias);
    viewModel = await BuildAliasViewModel(viewModel);

    return View("_AliasList", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> DeleteAlias(Guid id, ViewModels.SiteEditor viewModel)
  {
    await this.SiteManager.DeleteAlias(viewModel.Site, id);
    viewModel = await BuildAliasViewModel(viewModel);

    return View("_AliasList", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> AddUserProfileProperty(ViewModels.SiteEditor viewModel)
  {
    viewModel = await BuildViewModel(viewModel);
    viewModel.Property = new();

    return View("UserProfilePropertyEditor", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> EditUserProfileProperty(ViewModels.SiteEditor viewModel, Guid id)
  {
    viewModel = await BuildViewModel(viewModel);
    viewModel.Property = await this.SiteManager.GetUserProfileProperty(id);

    return View("UserProfilePropertyEditor", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> DeleteUserProfileProperty(ViewModels.SiteEditor viewModel, Guid id)
  {
    await this.SiteManager.DeleteUserProfileProperty(viewModel.Site, id);
    viewModel.Site.UserProfileProperties = (await this.SiteManager.Get(viewModel.Site.Id)).UserProfileProperties;

    return View("_UserProfilePropertiesList", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> MovePropertyDown(ViewModels.SiteEditor viewModel, Guid id)
  {
    await this.SiteManager.MoveUserProfilePropertyDown(viewModel.Site, id);
    viewModel.Site.UserProfileProperties = (await this.SiteManager.Get(viewModel.Site.Id)).UserProfileProperties;
    ModelState.Clear();
    return View("_UserProfilePropertiesList", await BuildViewModel(viewModel)); // viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> MovePropertyUp(ViewModels.SiteEditor viewModel, Guid id)
  {
    await this.SiteManager.MoveUserProfilePropertyUp(viewModel.Site, id);
    viewModel.Site.UserProfileProperties = (await this.SiteManager.Get(viewModel.Site.Id)).UserProfileProperties;
    ModelState.Clear();
    return View("_UserProfilePropertiesList", await BuildViewModel(viewModel)); // viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> MoveCategoryDown(ViewModels.SiteEditor viewModel, string category)
  {
    await MoveCategoryDown(viewModel.Site, category);

    return View("_UserProfilePropertiesList", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> MoveCategoryUp(ViewModels.SiteEditor viewModel, string category)
  {
    await MoveCategoryUp(viewModel.Site, category);

    return View("_UserProfilePropertiesList", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SaveUserProfileProperty(ViewModels.SiteEditor viewModel)
  {
    //ModelState.Clear();
    await this.SiteManager.SaveUserProfileProperty(viewModel.Site, viewModel.Property);
    //viewModel.Site.UserProfileProperties = (await this.SiteManager.Get(viewModel.Site.Id)).UserProfileProperties;

    return View("_UserProfilePropertiesList", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> Select(ViewModels.SiteEditor viewModel)
  {
    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SelectAnotherCssFile(ViewModels.SiteEditor viewModel)
  {
    viewModel.SelectedCssFile.ClearSelection();
    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SelectAnotherIcon(ViewModels.SiteEditor viewModel)
  {
    viewModel.SelectedIconFile.ClearSelection();
    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SelectAnotherLogo(ViewModels.SiteEditor viewModel)
  {
    viewModel.SelectedLogoFile.ClearSelection();
    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> UploadLogo(ViewModels.SiteEditor viewModel, [FromForm] IFormFile logoFile)
  {
    if (logoFile != null)
    {
      viewModel.SelectedLogoFile.Parent = await this.FileSystemManager.GetFolder(viewModel.Site, viewModel.SelectedLogoFile.Parent.Id);
      using (System.IO.Stream fileStream = logoFile.OpenReadStream())
      {
        viewModel.SelectedLogoFile = await this.FileSystemManager.SaveFile(viewModel.Site, viewModel.SelectedLogoFile.Provider, viewModel.SelectedLogoFile.Parent.Path, logoFile.FileName, fileStream, false);
      }
    }
    else
    {
      return BadRequest();
    }

    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> UploadCssFile(ViewModels.SiteEditor viewModel, [FromForm] IFormFile cssFile)
  {
    if (cssFile != null)
    {
      viewModel.SelectedCssFile.Parent = await this.FileSystemManager.GetFolder(viewModel.Site, viewModel.SelectedCssFile.Parent.Id);
      using (System.IO.Stream fileStream = cssFile.OpenReadStream())
      {
        viewModel.SelectedCssFile = await this.FileSystemManager.SaveFile(viewModel.Site, viewModel.SelectedCssFile.Provider, viewModel.SelectedCssFile.Parent.Path ?? "/", cssFile.FileName, fileStream, true);
      }
    }
    else
    {
      return BadRequest();
    }

    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> UploadIcon(ViewModels.SiteEditor viewModel, [FromForm] IFormFile iconFile)
  {
    if (iconFile != null)
    {
      viewModel.SelectedIconFile.Parent = await this.FileSystemManager.GetFolder(viewModel.Site, viewModel.SelectedIconFile.Parent.Id);
      using (System.IO.Stream fileStream = iconFile.OpenReadStream())
      {
        viewModel.SelectedIconFile = await this.FileSystemManager.SaveFile(viewModel.Site, viewModel.SelectedIconFile.Provider, viewModel.SelectedIconFile.Parent.Path, iconFile.FileName, fileStream, false);
      }
    }
    else
    {
      return BadRequest();
    }

    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> CreateSiteCss(ViewModels.SiteEditor viewModel)
  {
    const string SITE_CSS_TEMPLATE = "Areas\\Admin\\Views\\Sites\\default-site.css";
    System.IO.Stream content;

    IFileInfo defaultCssFile = this.WebHostEnvironment.ContentRootFileProvider.GetFileInfo(SITE_CSS_TEMPLATE);
    if (defaultCssFile.Exists)
    {
      content = defaultCssFile.CreateReadStream();
    }
    else
    {
      content = new System.IO.MemoryStream();
      byte[] defaultCss = System.Text.Encoding.UTF8.GetBytes("{\n}");
      content.Write(defaultCss, 0, defaultCss.Length);
    }

    viewModel.SelectedCssFile.Parent = await this.FileSystemManager.GetFolder(viewModel.Site, viewModel.SelectedCssFile.Parent.Id);
    viewModel.SelectedCssFile = await this.FileSystemManager.SaveFile(viewModel.Site, viewModel.SelectedCssFile.Provider, viewModel.SelectedCssFile.Parent.Path ?? "", "site.css", content, false);

    content.Close();

    return View("Editor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> EditSiteCss(ViewModels.SiteEditor viewModel)
  {
    using (System.IO.Stream cssContent = await this.FileSystemManager.GetFileContents(viewModel.Site, viewModel.SelectedCssFile))
    {
      System.IO.StreamReader reader = new(cssContent);

      viewModel.CssContent = await reader.ReadToEndAsync();
    }

    ModelState.Clear();

    return View("_CssEditor", await BuildViewModel(viewModel));
  }

  [HttpPost]
  public async Task<ActionResult> SaveSiteCss(ViewModels.SiteEditor viewModel)
  {
    byte[] editedCss = System.Text.Encoding.UTF8.GetBytes(viewModel.CssContent);
    System.IO.MemoryStream content = new();
    content.Write(editedCss, 0, editedCss.Length);

    viewModel.SelectedCssFile = await this.FileSystemManager.RefreshProperties(viewModel.Site, viewModel.SelectedCssFile);
    viewModel.SelectedCssFile = await this.FileSystemManager.SaveFile(viewModel.Site, viewModel.SelectedCssFile.Provider, viewModel.SelectedCssFile.Parent.Path, viewModel.SelectedCssFile.Name, content, true);

    content.Close();

    return View("Editor", await BuildViewModel(viewModel));
  }


  [HttpPost]
  public async Task<ActionResult> Save(ViewModels.SiteEditor viewModel)
  {
    Boolean isNew = false;
    Dictionary<Guid, Guid> roleIdSubstitutions = new();

    // Not selecting a file is a valid choice, so we remove any validation errors for the logo/icon file controls
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.SelectedCssFile)}.{nameof(ViewModels.SiteEditor.SelectedCssFile.Id)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.SelectedIconFile)}.{nameof(ViewModels.SiteEditor.SelectedIconFile.Id)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.SelectedLogoFile)}.{nameof(ViewModels.SiteEditor.SelectedLogoFile.Id)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.Site)}.{nameof(ViewModels.SiteEditor.Site.DefaultSiteAlias)}.{nameof(ViewModels.SiteEditor.Site.DefaultSiteAlias.Alias)}");

    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.Site)}.{nameof(ViewModels.SiteEditor.Site.AdministratorsRole)}.{nameof(ViewModels.SiteEditor.Site.AdministratorsRole.Name)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.Site)}.{nameof(ViewModels.SiteEditor.Site.AllUsersRole)}.{nameof(ViewModels.SiteEditor.Site.AllUsersRole.Name)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.Site)}.{nameof(ViewModels.SiteEditor.Site.AnonymousUsersRole)}.{nameof(ViewModels.SiteEditor.Site.AnonymousUsersRole.Name)}");
    ControllerContext.ModelState.Remove($"{nameof(ViewModels.SiteEditor.Site)}.{nameof(ViewModels.SiteEditor.Site.RegisteredUsersRole)}.{nameof(ViewModels.SiteEditor.Site.RegisteredUsersRole.Name)}");

    ControllerContext.ModelState.RemoveAll<ViewModels.SiteEditor>(viewModel => viewModel.Site.SiteGroup);

    if (viewModel.Site.DefaultContainerDefinition != null && viewModel.Site.DefaultContainerDefinition.Id == Guid.Empty)
    {
      viewModel.Site.DefaultContainerDefinition = null;
    }

    if (viewModel.Site.DefaultLayoutDefinition != null && viewModel.Site.DefaultLayoutDefinition.Id == Guid.Empty)
    {
      viewModel.Site.DefaultLayoutDefinition = null;
    }

    // Validate the site home directory.  
    ModelStateDictionary modelState = viewModel.Site.ValidateHomeDirectory($"{nameof(viewModel.Site)}.{nameof(viewModel.Site.HomeDirectory)}");
    if (!modelState.IsValid)
    {
      return BadRequest(modelState);
    }

    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    if (viewModel.Site.Id == Guid.Empty)
    {
      isNew = true;
    }

    if (viewModel.AllowPublicRegistration)
    {
      viewModel.Site.UserRegistrationOptions = viewModel.Site.UserRegistrationOptions |= Site.SiteUserRegistrationOptions.SignupAllowed;
    }
    else
    {
      viewModel.Site.UserRegistrationOptions = Site.SiteUserRegistrationOptions.NoSignup;
    }

    if (viewModel.RequireApproval)
    {
      viewModel.Site.UserRegistrationOptions = viewModel.Site.UserRegistrationOptions |= Site.SiteUserRegistrationOptions.RequireApproval;
    }
    else
    {
      viewModel.Site.UserRegistrationOptions &= ~Site.SiteUserRegistrationOptions.RequireApproval;
    }

    if (viewModel.RequireEmailVerification)
    {
      viewModel.Site.UserRegistrationOptions = viewModel.Site.UserRegistrationOptions |= Site.SiteUserRegistrationOptions.RequireEmailVerification;
    }
    else
    {
      viewModel.Site.UserRegistrationOptions &= ~Site.SiteUserRegistrationOptions.RequireEmailVerification;
    }

    viewModel.Site.SetSiteMailTemplates(viewModel.SiteTemplateSelections);

    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_LOGIN, viewModel.LoginPageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_USERREGISTER, viewModel.UserRegisterPageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_USERPROFILE, viewModel.UserProfilePageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_USERCHANGEPASSWORD, viewModel.UserChangePasswordPageId);

    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_TERMS, viewModel.TermsPageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_PRIVACY, viewModel.PrivacyPageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_ERROR, viewModel.ErrorPageId);
    viewModel.Site.SiteSettings.TrySetValue(Site.SitePagesKeys.SITEPAGE_NOTFOUND, viewModel.NotFoundPageId);

    viewModel.Site.SiteSettings.TrySetValue(Site.SiteFilesKeys.CSSFILE_FILEID, viewModel.SelectedCssFile?.Id);
    viewModel.Site.SiteSettings.TrySetValue(Site.SiteFilesKeys.FAVICON_FILEID, viewModel.SelectedIconFile?.Id);
    viewModel.Site.SiteSettings.TrySetValue(Site.SiteFilesKeys.LOGO_FILEID, viewModel.SelectedLogoFile?.Id);

    await this.SiteManager.Save(viewModel.Site);

    if (isNew)
    {
      if (viewModel.Site.SiteGroup != null && viewModel.Site.SiteGroup.Id != Guid.Empty)
      {
        // if the new site has a site group assigned, use roles from the site group's primary site
        // this saves us creating a set of roles that won't be used, and also ensures that permissions for items that 
        // are imported from a template use the right role IDs.
        SiteGroup siteGroup = await this.SiteGroupManager.Get(viewModel.Site.SiteGroup.Id);

        // save swapped role IDs for use when importing site template
        roleIdSubstitutions.Add(viewModel.Site.AdministratorsRole.Id, siteGroup.PrimarySite.AdministratorsRole.Id);
        roleIdSubstitutions.Add(viewModel.Site.RegisteredUsersRole.Id, siteGroup.PrimarySite.RegisteredUsersRole.Id);
        roleIdSubstitutions.Add(viewModel.Site.AnonymousUsersRole.Id, siteGroup.PrimarySite.AnonymousUsersRole.Id);
        roleIdSubstitutions.Add(viewModel.Site.AllUsersRole.Id, siteGroup.PrimarySite.AllUsersRole.Id);

        viewModel.Site.AdministratorsRole = siteGroup.PrimarySite.AdministratorsRole;
        viewModel.Site.RegisteredUsersRole = siteGroup.PrimarySite.RegisteredUsersRole;
        viewModel.Site.AnonymousUsersRole = siteGroup.PrimarySite.AnonymousUsersRole;
        viewModel.Site.AllUsersRole = siteGroup.PrimarySite.AllUsersRole;
      }
      else
      {
        // new sites are originally saved with null roles, because the roles can't be created until the site record exists.  Create
        // roles, update site.
        viewModel.Site.AdministratorsRole.Type = Role.RoleType.System;
        await this.RoleManager.Save(viewModel.Site, viewModel.Site.AdministratorsRole);
        viewModel.Site.RegisteredUsersRole.Type = Role.RoleType.System;
        await this.RoleManager.Save(viewModel.Site, viewModel.Site.RegisteredUsersRole);
        viewModel.Site.AnonymousUsersRole.Type = Role.RoleType.System | Role.RoleType.Restricted;
        await this.RoleManager.Save(viewModel.Site, viewModel.Site.AnonymousUsersRole);
        viewModel.Site.AllUsersRole.Type = Role.RoleType.System | Role.RoleType.Restricted;
        await this.RoleManager.Save(viewModel.Site, viewModel.Site.AllUsersRole);
      }

      if (viewModel.Site.DefaultLayoutDefinition?.Id == Guid.Empty )
      {
        viewModel.Site.DefaultLayoutDefinition = null;
      }
      if (viewModel.Site.DefaultContainerDefinition?.Id == Guid.Empty)
      {
        viewModel.Site.DefaultContainerDefinition = null;
      }

      await this.SiteManager.Save(viewModel.Site);

      if (!String.IsNullOrEmpty(viewModel.SelectedTemplate))
      {
        // if a template was selected, use it to create site content
        Nucleus.Abstractions.Models.Export.SiteTemplate template = await this.SiteManager.ReadTemplateTempFile(viewModel.SelectedTemplate);

        // import items from the template into our new site
        template.Site = await this.SiteManager.Get(viewModel.Site.Id);

        // special handling for site roles when a site group is selected
        if (viewModel.Site.SiteGroup != null && viewModel.Site.SiteGroup.Id != Guid.Empty)
        {
          template.RoleGroups = [];
          template.Roles = [];
          foreach (var page in template.Pages)
          {
            foreach (var permission in page.Permissions)
            {
              if (roleIdSubstitutions.ContainsKey(permission.Role.Id))
              {
                permission.Role.Id = roleIdSubstitutions[permission.Role.Id];
              }
            }

            foreach (var module in page.Modules)
            {
              foreach (var permission in module.Permissions)
              {
                if (roleIdSubstitutions.ContainsKey(permission.Role.Id))
                {
                  permission.Role.Id = roleIdSubstitutions[permission.Role.Id];
                }
              }
            }
          }

          viewModel.Site = await this.SiteManager.Import(template);
        }
      }
    }

    if (viewModel.IsCurrentSiteEditor)
    {
      return Ok();
    }
    else
    {
      return View("Index", await BuildViewModel());
    }
  }

  private async Task<ViewModels.SiteIndex> BuildViewModel()
  {
    IEnumerable<Site> sites = await this.SiteManager.List();

    ViewModels.SiteIndex viewModel = new()
    {
      // group sites by main site/site groups
      Sites = sites.Where(site => site.SiteGroup == null)
        .OrderBy(site => site.Name)
        .Select(site => new ViewModels.SiteIndex.MainSite() 
        { 
          Site = site,
          GroupSites = sites.Where(groupSite => groupSite.SiteGroup != null && groupSite.SiteGroup.PrimarySite.Id == site.Id)
            .OrderBy(site => site.Name)
        })
    };   
        

    List<Tuple<string, string>> templates = [];

    foreach (FileInfo templateFile in TemplatesFolder().EnumerateFiles("*.xml").OrderBy(file => file.Name).ToList())
    {
      using (System.IO.Stream stream = templateFile.OpenRead())
      {
        Nucleus.Abstractions.Models.Export.SiteTemplate template = await this.SiteManager.ParseTemplate(stream);

        if (String.IsNullOrEmpty(template.Name))
        {
          template.Name = System.IO.Path.GetFileNameWithoutExtension(templateFile.Name).Replace('-', ' ');
        }

        Abstractions.Models.Export.SiteTemplate templateItem = new() { Name = template.Name, Description = template.Description };
        // exclude empty-site-template: this is the same as not selecting a template
        if (!templateFile.Name.Equals("empty-site-template.xml", StringComparison.Ordinal))
        {
          // templates are sorted by file name, but the default template is always first
          if (templateFile.Name.Equals("default-site-template.xml", StringComparison.Ordinal))
          {
            templates.Insert(0, new(templateFile.Name, templateItem.Name));
          }
          else
          {
            templates.Add(new(templateFile.Name, templateItem.Name));
          }
        }
      }
    }

    viewModel.SiteTemplates = templates.Count == 0 ? null : new SelectList(templates.Select(item => new { Key = item.Item1, Name = item.Item2 }), "Key", "Name");

    return viewModel;
  }

  private async Task<ViewModels.SiteEditor> BuildAliasViewModel(ViewModels.SiteEditor viewModel)
  {
    Site siteData = await this.SiteManager.Get(viewModel.Site.Id);
    viewModel.Site.Aliases = siteData.Aliases;
    viewModel.Site.DefaultSiteAlias = siteData.DefaultSiteAlias;

    return viewModel;
  }

  private async Task<ViewModels.SiteEditor> BuildViewModel(ViewModels.SiteEditor viewModel)
  {
    // Aliases are not held in hidden fields & are lost between postbacks
    Site fullSite = await this.SiteManager.Get(viewModel.Site.Id);

    if (viewModel.Site.SiteGroup != null && viewModel.Site.SiteGroup.Id != Guid.Empty)
    {
      viewModel.Site.SiteGroup = await this.SiteGroupManager.Get(viewModel.Site.SiteGroup.Id);
      viewModel.Site.SiteGroup.PrimarySite = await this.SiteManager.Get(viewModel.Site.SiteGroup.PrimarySite.Id);
    }

    if (fullSite != null)
    {
      viewModel.Site.Aliases = fullSite?.Aliases;
      viewModel.Site.UserProfileProperties = fullSite?.UserProfileProperties;

      viewModel.AllowPublicRegistration = fullSite.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.SignupAllowed);
      viewModel.RequireApproval = fullSite.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.RequireApproval);
      viewModel.RequireEmailVerification = fullSite.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.RequireEmailVerification);

      // create home folder & set site files - existing sites only (not for new sites): This is because the user has not 
      // yet had a chance to enter a home directory. We don't show the file selectors until the new site has been saved.
      try
      {
        await this.FileSystemManager.GetFolder(viewModel.Site, this.FileSystemManager.ListProviders().First().Key, "");
      }
      catch (FileNotFoundException)
      {
        // create home directory if it doesn't exist
        await this.FileSystemManager.CreateFolder(viewModel.Site, this.FileSystemManager.ListProviders().First().Key, "", "");
      }

      viewModel.SelectedCssFile = await this.FileSystemManager.RefreshProperties(viewModel.Site, viewModel.SelectedCssFile);
      viewModel.SelectedIconFile = await this.FileSystemManager.RefreshProperties(viewModel.Site, viewModel.SelectedIconFile);
      viewModel.SelectedLogoFile = await this.FileSystemManager.RefreshProperties(viewModel.Site, viewModel.SelectedLogoFile);
    }

    viewModel.IsCurrentSite = (viewModel.Site.Id == this.Context.Site.Id);

    viewModel.MailTemplates = await this.MailTemplateManager.List(viewModel.Site, typeof(Abstractions.Models.Mail.Template.UserMailTemplateData));

    viewModel.Pages = await this.PageManager.List(viewModel.Site);
    viewModel.PageMenu = await this.PageManager.GetAdminMenu(viewModel.Site, null, this.ControllerContext.HttpContext.User, 1);
    viewModel.Roles = await this.RoleManager.List(viewModel.Site);
    viewModel.Layouts = (await this.LayoutManager.List()).InsertDefaultListItem();
    viewModel.Containers = (await this.ContainerManager.List()).InsertDefaultListItem();

    List<SiteGroup> groups = await this.SiteGroupManager.List();
    if (groups.Any(group => group.PrimarySite?.Id == viewModel.Site.Id))
    {
      // if this site is the primary site for ANY site group, don't allow assignment of a site group
      viewModel.SiteGroups = [];
    }
    else
    {
      // only allow assignment to site groups which have a primary site assigned
      viewModel.SiteGroups = groups.Where(group => group.PrimarySite != null).ToList();
    }

    viewModel.DataTypeValueLists = await this.ListManager.List(viewModel.Site);
    viewModel.UserProfilePropertyCategories = viewModel.Site.UserProfileProperties?
      .Select(profileProperty => profileProperty.Category)
      .Distinct() ?? [];

    return viewModel;
  }

  private async Task<ViewModels.SiteEditor> BuildViewModel(Site site, Boolean isCurrentSiteEditor)
  {
    ViewModels.SiteEditor viewModel = new()
    {
      Site = site,
      IsCurrentSiteEditor = isCurrentSiteEditor,

      AllowPublicRegistration = site.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.SignupAllowed),
      RequireApproval = site.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.RequireApproval),
      RequireEmailVerification = site.UserRegistrationOptions.HasFlag(Site.SiteUserRegistrationOptions.RequireEmailVerification)
    };

    viewModel.SiteTemplateSelections = viewModel.Site.GetSiteTemplateSelections();

    //viewModel.SitePages = viewModel.Site.GetSitePages();

    viewModel.LoginPageId = viewModel.Site.GetSitePages().LoginPageId;
    viewModel.UserRegisterPageId = viewModel.Site.GetSitePages().UserRegisterPageId;
    viewModel.UserProfilePageId = viewModel.Site.GetSitePages().UserProfilePageId;
    viewModel.UserChangePasswordPageId = viewModel.Site.GetSitePages().UserChangePasswordPageId;

    viewModel.TermsPageId = viewModel.Site.GetSitePages().TermsPageId;
    viewModel.PrivacyPageId = viewModel.Site.GetSitePages().PrivacyPageId;
    viewModel.ErrorPageId = viewModel.Site.GetSitePages().ErrorPageId;
    viewModel.NotFoundPageId = viewModel.Site.GetSitePages().NotFoundPageId;

    if (viewModel.SelectedCssFile == null)
    {
      if (site.SiteSettings.TryGetValue(Site.SiteFilesKeys.CSSFILE_FILEID, out Guid cssFileId))
      {
        if (cssFileId != Guid.Empty)
        {
          viewModel.SelectedCssFile = new()
          {
            Id = cssFileId
          };
        }
      }
    }

    if (viewModel.SelectedIconFile == null)
    {
      if (site.SiteSettings.TryGetValue(Site.SiteFilesKeys.FAVICON_FILEID, out Guid iconFileId))
      {
        if (iconFileId != Guid.Empty)
        {
          viewModel.SelectedIconFile = new()
          {
            Id = iconFileId
          };
        }
      }
    }

    if (viewModel.SelectedLogoFile == null)
    {
      if (site.SiteSettings.TryGetValue(Site.SiteFilesKeys.LOGO_FILEID, out Guid logoFileId))
      {
        if (logoFileId != Guid.Empty)
        {
          viewModel.SelectedLogoFile = new()
          {
            Id = logoFileId
          };
        }
      }
    }

    return await BuildViewModel(viewModel);
  }

  private DirectoryInfo TemplatesFolder()
  {
    string path = Path.Combine(Path.Combine(System.IO.Path.Combine(this.WebHostEnvironment.ContentRootPath, "Setup"), "Templates"), "Site");
    return new DirectoryInfo(path);
  }

  private async Task MoveCategoryDown(Site site, string category)
  {
    IEnumerable<UserProfileProperty> userProfileProperties = (await this.SiteManager.Get(site.Id)).UserProfileProperties.OrderBy(prop => prop.SortOrder);

    // Get the following category that is to be swapped with the original category
    string nextCategory = userProfileProperties
      .Select(prop => prop.Category)
      .Distinct()
      .SkipWhile(cat => cat != category)  // Skips all the elements until the matching one.
      .Skip(1)  // Get the next category
      .FirstOrDefault();

    await SortCategories(site, userProfileProperties, category, nextCategory);
  }

  private async Task MoveCategoryUp(Site site, string category)
  {
    IEnumerable<UserProfileProperty> userProfileProperties = (await this.SiteManager.Get(site.Id)).UserProfileProperties.OrderBy(prop => prop.SortOrder);

    // Get the category that is to be swapped with the original category.
    string precedingCategory = userProfileProperties
      .Select(prop => prop.Category)
      .Distinct()
      .TakeWhile(cat => cat != category)  // Gets the previous category until it matches current category
      .LastOrDefault();

    await SortCategories(site, userProfileProperties, precedingCategory, category);
  }

  private async Task SortCategories(Site site, IEnumerable<UserProfileProperty> userProfileProperties, string firstCategory, string secondCategory)
  {
    List<UserProfileProperty> sortedUserProfileProperties = [];

    // Get the initial categories prior to the swapped categories.
    sortedUserProfileProperties.AddRange(userProfileProperties.TakeWhile(prop => prop.Category != firstCategory));

    // Swap the categories.
    sortedUserProfileProperties.AddRange(userProfileProperties.Where(prop => prop.Category == secondCategory));
    sortedUserProfileProperties.AddRange(userProfileProperties.Where(prop => prop.Category == firstCategory));

    // Get the remaining categories after the swapped categories.
    sortedUserProfileProperties.AddRange(userProfileProperties.SkipWhile(prop => prop.Category != secondCategory).Where(prop => prop.Category != secondCategory));

    // Save the sorted list
    foreach (var sortedProperty in sortedUserProfileProperties.Select((Property, Index) => new { Property, Index }))
    {
      sortedProperty.Property.SortOrder = (sortedProperty.Index + 1) * 10;
      // Save the updated sorted properties
      await this.SiteManager.SaveUserProfileProperty(site, sortedProperty.Property);
    }
  }
}
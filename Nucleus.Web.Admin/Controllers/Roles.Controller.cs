using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Excel;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class RolesController : Controller
{
  private ILogger<RolesController> Logger { get; }
  private IRoleManager RoleManager { get; }
  private IUserManager UserManager { get; }
  private IRoleGroupManager RoleGroupManager { get; }
  private Context Context { get; }

  public RolesController(Context context, ILogger<RolesController> logger, IRoleManager roleManager, IUserManager userManager, IRoleGroupManager roleGroupManager)
  {
    this.Context = context;
    this.Logger = logger;
    this.RoleManager = roleManager;
    this.RoleGroupManager = roleGroupManager;
    this.UserManager = userManager;
  }

  /// <summary>
  /// Display the roles list
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel());
  }

  /// <summary>
  /// Display the roles list
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> List(ViewModels.RoleIndex viewModel)
  {
    return View("_RolesList", await BuildViewModel(viewModel));
  }

  /// <summary>
  /// Display the role editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Editor(Guid id)
  {
    ViewModels.RoleEditor viewModel;

    viewModel = await BuildViewModel(id == Guid.Empty ? await RoleManager.CreateNew() : await RoleManager.Get(id));

    return View("Editor", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> AddRole()
  {
    return View("Editor", await BuildViewModel(new Role()));
  }

  [HttpPost]
  public async Task<ActionResult> Save(ViewModels.RoleEditor viewModel)
  {
    if (viewModel.Role.RoleGroup?.Id == Guid.Empty)
    {
      viewModel.Role.RoleGroup = null;
      ControllerContext.ModelState.Remove("Role.RoleGroup.Id");
    }
    ControllerContext.ModelState.Remove("Role.RoleGroup.Name");

    // Read role type from the database.  We also don't want to add it to the UI as a hidden input, because the other flag values are sensitive.
    if (viewModel.Role.Id != Guid.Empty)
    {
      viewModel.Role.Type = (await this.RoleManager.Get(viewModel.Role.Id))?.Type ?? Role.RoleType.Normal;
    }

    if (viewModel.Role.Type.HasFlag(Role.RoleType.System))
    {
      // special handling for system roles. The only property that can be updated for system roles is the description
      string description = viewModel.Role.Description;
      viewModel.Role = await this.RoleManager.Get(viewModel.Role.Id);
      viewModel.Role.Description = description;
    }
    else
    {
      if (!ControllerContext.ModelState.IsValid)
      {
        return BadRequest(ControllerContext.ModelState);
      }


      if (viewModel.IsAutoRole)
      {
        if (viewModel.Role.Type.HasFlag(Role.RoleType.Restricted))
        {
          // restricted roles can't have users added or removed
          return BadRequest("Role types restricted and auto cannot be combined.");
        }
        else if (viewModel.Role.Type.HasFlag(Role.RoleType.System))
        {
          // restricted roles can't have users added or removed
          return BadRequest("Role types system and auto cannot be combined.");
        }
        else
        {
          // add auto flag
          viewModel.Role.Type = viewModel.Role.Type | Role.RoleType.AutoAssign;
        }
      }
      else
      {
        // remove auto flag
        viewModel.Role.Type = viewModel.Role.Type & ~Role.RoleType.AutoAssign;
      }

      if (viewModel.IsDisabled)
      {
        if (viewModel.Role.Type.HasFlag(Role.RoleType.Restricted))
        {
          // restricted roles can't have users added or removed
          return BadRequest("Role types restricted and disabled cannot be combined.");
        }
        if (viewModel.Role.Type.HasFlag(Role.RoleType.Disabled))
        {
          // restricted roles can't have users added or removed
          return BadRequest("Role types system and disabled cannot be combined.");
        }
        else
        {
          // add disabled flag
          viewModel.Role.Type = viewModel.Role.Type | Role.RoleType.Disabled;
        }
      }
      else
      {
        // remove disabled flag
        viewModel.Role.Type = viewModel.Role.Type & ~Role.RoleType.Disabled;
      }
    }

    await this.RoleManager.Save(this.Context.Site, viewModel.Role);

    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> DeleteRole(ViewModels.RoleEditor viewModel)
  {
    if (viewModel.Role.RoleGroup.Id == Guid.Empty)
    {
      viewModel.Role.RoleGroup = null;
    }
    await this.RoleManager.Delete(viewModel.Role);
    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> DeleteUserRole(ViewModels.RoleEditor viewModel, Guid userId)
  {
    User user = await this.UserManager.Get(userId);

    await this.UserManager.RemoveRole(user, viewModel.Role.Id);
    await this.UserManager.Save(this.Context.Site, user);

    return await ListUsersInRole(viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> ListUsersInRole(ViewModels.RoleEditor viewModel)
  {
    viewModel.Site = this.Context.Site;

    if (!viewModel.Role.Type.HasFlag(Role.RoleType.Restricted))
    {
      // read users
      viewModel.Users = await this.UserManager.ListUsersInRole(viewModel.Role, viewModel.Users);
    }

    return View("_UsersList", viewModel);
  }

  /// <summary>
  /// Export all roles to excel.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Export()
  {
    IEnumerable<Role> roles = await this.RoleManager.List(this.Context.Site);

    var exporter = new Nucleus.Extensions.Excel.ExcelWriter<Role>();

    exporter.AddColumn(role => role.Id);
    exporter.AddColumn(role => role.Name);
    exporter.AddColumn(role => role.Description);

    exporter.AddColumn("RoleGroup", "Role Group", ClosedXML.Excel.XLDataType.Text, role => role.RoleGroup == null ? "" : role.RoleGroup.Name);

    exporter.AddColumn(role => role.Type);
    exporter.AddColumn(role => role.DateAdded);
    exporter.AddColumn(role => role.DateChanged);

    exporter.Worksheet.Name = "Roles";
    exporter.Export(roles);

    return File(exporter.GetOutputStream(), ExcelWorksheet.MIMETYPE_EXCEL, $"Roles Export {DateTime.UtcNow}.xlsx");
  }

  /// <summary>
  /// Export all roles to excel.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> ExportRoleUsers(Guid id)
  {
    Role role = await this.RoleManager.Get(id);
    IList<User> users = await this.UserManager.ListUsersInRole(role);

    var exporter = new ExcelWriter<User>
    (
    ExcelWorksheet.Modes.IncludeSpecifiedPropertiesOnly
    );

    exporter.AddColumn(user => user.Id);
    exporter.AddColumn(user => user.UserName);
    exporter.AddColumn(user => user.Approved);
    exporter.AddColumn(user => user.Verified);
    exporter.AddColumn(user => user.Roles);

    foreach (UserProfileProperty profileProperty in this.Context.Site.UserProfileProperties)
    {
      exporter.AddColumn(profileProperty.Name, profileProperty.Name, ClosedXML.Excel.XLDataType.Text,
        user => user.Profile
          .Where(profile => profile.UserProfileProperty.Id == profileProperty.Id)
          .Select(profileValue => profileValue.Value)
          .FirstOrDefault());
    }

    exporter.AddColumn(user => user.DateAdded);
    exporter.AddColumn(user => user.DateChanged);

    exporter.Worksheet.Name = "Users";
    exporter.Export(users);

    return File(exporter.GetOutputStream(), ExcelWriter.MIMETYPE_EXCEL, $"Role {role.Name} Users Export {DateTime.UtcNow}.xlsx");
  }

  private async Task<ViewModels.RoleIndex> BuildViewModel()
  {
    return await BuildViewModel(new ViewModels.RoleIndex());
  }

  private async Task<ViewModels.RoleIndex> BuildViewModel(ViewModels.RoleIndex viewModel)
  {
    viewModel.Roles = await this.RoleManager.List(this.Context.Site, viewModel.Roles, true);

    List<Guid> siteRoles = [];
    if (this.Context.Site.AdministratorsRole != null || this.Context.Site.AdministratorsRole.Id != Guid.Empty) { siteRoles.Add(this.Context.Site.AdministratorsRole.Id); }
    if (this.Context.Site.RegisteredUsersRole != null || this.Context.Site.RegisteredUsersRole.Id != Guid.Empty) { siteRoles.Add(this.Context.Site.RegisteredUsersRole.Id); }
    if (this.Context.Site.AllUsersRole != null || this.Context.Site.AllUsersRole.Id != Guid.Empty) { siteRoles.Add(this.Context.Site.AllUsersRole.Id); }
    if (this.Context.Site.AnonymousUsersRole != null || this.Context.Site.AnonymousUsersRole.Id != Guid.Empty) { siteRoles.Add(this.Context.Site.AnonymousUsersRole.Id); }

    viewModel.SiteRoleIds = siteRoles;

    return viewModel;
  }

  private async Task<ViewModels.RoleEditor> BuildViewModel(Role role)
  {
    ViewModels.RoleEditor viewModel = new()
    {
      Site = this.Context.Site,

      Role = role,
      IsAutoRole = role.Type.HasFlag(Role.RoleType.AutoAssign),
      IsDisabled = role.Type.HasFlag(Role.RoleType.Disabled),

      RoleGroups = await this.RoleGroupManager.List(this.Context.Site)
    };

    if (!viewModel.Role.Type.HasFlag(Role.RoleType.Restricted))
    {
      // read users
      viewModel.Users = await this.UserManager.ListUsersInRole(viewModel.Role, viewModel.Users);
    }

    return viewModel;
  }
}

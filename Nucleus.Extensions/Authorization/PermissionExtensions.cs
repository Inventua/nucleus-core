using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Extensions.Authorization;

/// <summary>
/// Extensions used to check the a user's permissions.
/// </summary>
public static class PermissionExtensions
{
  /// <summary>
  /// Name of the cookie used to track whether the user is in "edit mode".
  /// </summary>
  public const string EDIT_COOKIE_NAME = "nucleus_editmode";

  /// <summary>
  /// Name of the cookie used to store the user's selected control panel docking location.
  /// </summary>
  public const string CONTROL_PANEL_DOCKING_COOKIE_NAME = "nucleus_control_panel_docking";

  /// <summary>
  /// Name of the cookie used to store the user's selected control panel theme.
  /// </summary>
  public const string CONTROL_PANEL_THEME_COOKIE_NAME = "nucleus_control_panel_theme";

  /// <summary>
  /// Returns a true/false value indicating whether the user is allowed to access the resource represented by the specified permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <param name="site"></param>
  /// <param name="user"></param>
  /// <returns></returns>
  public static Boolean IsValid(this Permission permission, Site site, ClaimsPrincipal user)
  {
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    if (permission.IsAccessAllowed() && permission.Role != null)
    {
      if (user.IsInRole(permission.Role.Name))
      {
        return true;
      }

      if (user.HasClaim(claim => claim.Type == ClaimTypes.Anonymous) && permission.Role.Id == site.AnonymousUsersRole?.Id)
      {
        return true;
      }

      if (permission.Role.Id == site.AllUsersRole?.Id)
      {
        return true;
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="Page"/> View permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsPageViewPermission(this Permission permission)
  {
    return IsPageViewPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission type is a <see cref="Page"/> View permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsPageViewPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.PAGE_VIEW;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="Page"/> Edit permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsPageEditPermission(this Permission permission)
  {
    return IsPageEditPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission type is a <see cref="Page"/> Edit permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsPageEditPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.PAGE_EDIT;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="Folder"/> View permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsFolderViewPermission(this Permission permission)
  {
    return IsFolderViewPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="Folder"/> View permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsFolderBrowsePermission(this Permission permission)
  {
    return IsFolderBrowsePermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission typeis a <see cref="Folder"/> View permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsFolderViewPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.FOLDER_VIEW;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission typeis a <see cref="Folder"/> View permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsFolderBrowsePermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.FOLDER_BROWSE;
  }


  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="Folder"/> Edit permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsFolderEditPermission(this Permission permission)
  {
    return IsFolderEditPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permissiontype  is a <see cref="Folder"/> Edit permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsFolderEditPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.FOLDER_EDIT;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="PageModule"/> View permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsModuleViewPermission(this Permission permission)
  {
    return IsModuleViewPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission type is a <see cref="PageModule"/> View permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsModuleViewPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.MODULE_VIEW;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission is a <see cref="PageModule"/> Edit permission.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsModuleEditPermission(this Permission permission)
  {
    return IsModuleEditPermission(permission.PermissionType);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission type is a <see cref="PageModule"/> Edit permission.
  /// </summary>
  /// <param name="permissionType"></param>
  /// <returns></returns>
  public static Boolean IsModuleEditPermission(this PermissionType permissionType)
  {
    return permissionType.Scope == PermissionType.PermissionScopes.MODULE_EDIT;
  }

  /// <summary>
  /// Returns a value specifying whether the user is in edit mode.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="context"></param>
  /// <returns></returns>
  public static Boolean IsEditing(this System.Security.Claims.ClaimsPrincipal user, Microsoft.AspNetCore.Http.HttpContext context)
  {
    Context nucleusContext = context.RequestServices.GetService<Context>();

    if (user.CanEditContent(nucleusContext.Site, nucleusContext.Page))
    {
      return IsEditModeOn(context);
    }

    if (nucleusContext.Module != null)
    {
      if (user.HasEditPermission(nucleusContext.Site, nucleusContext.Page, nucleusContext.Module))
      {
        return IsEditModeOn(context);
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a value specifying whether the user has permissions to edit the specified module and has clicked the control panel button to enable
  /// editing (which sets a cookie).
  /// </summary>
  /// <param name="user"></param>
  /// <param name="context"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <param name="module"></param>
  /// <returns></returns>
  public static Boolean IsEditing(this System.Security.Claims.ClaimsPrincipal user, Microsoft.AspNetCore.Http.HttpContext context, Site site, Page page, PageModule module)
  {
    if (user.HasEditPermission(site, page, module))
    {
      return IsEditModeOn(context);
    }

    return false;
  }

  /// <summary>
  /// Returns a value specifying whether the user has permissions to edit the specified page and has clicked the control panel button to enable
  /// editing (which sets a cookie).
  /// </summary>
  public static Boolean IsEditing(this System.Security.Claims.ClaimsPrincipal user, Microsoft.AspNetCore.Http.HttpContext context, Site site, Page page)
  {
    if (user.CanEditContent(site, page))
    {
      return IsEditModeOn(context);
    }

    return false;
  }

  private static Boolean IsEditModeOn(Microsoft.AspNetCore.Http.HttpContext context)
  {
    if (Boolean.TryParse(context.Request.Cookies[EDIT_COOKIE_NAME], out Boolean isEditMode))
    {
      return isEditMode;
    }

    return false;
  }

  /// <summary>
  /// Returns a value specifying whether the user has permission to edit content in any module on the specified page.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <returns></returns>
  public static Boolean CanEditContent(this System.Security.Claims.ClaimsPrincipal user, Site site, Page page)
  {
    if (page == null) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    if (user.HasEditPermission(site, page))
    {
      return true;
    }
    else
    {
      foreach (PageModule module in page.Modules)
      {
        if (user.HasEditPermission(site, page, module))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has the specified permission.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="permissions"></param>
  /// <param name="scope"></param>
  /// <returns></returns>
  public static Boolean HasPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, List<Permission> permissions, string scope)
  {
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    foreach (Permission permission in permissions)
    {
      if (permission.PermissionType.Scope == scope)
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has view rights for the module.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Page page)
  {
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    foreach (Permission permission in page.Permissions)
    {
      if (permission.IsPageViewPermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has edit rights for the module.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <returns></returns>
  public static Boolean HasEditPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Page page)
  {
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    foreach (Permission permission in page.Permissions)
    {

      if (permission.IsPageEditPermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Return whether the current user has permission to use the specified control panel extension.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="controlPanelExtension"></param>
  /// <param name="controllerType"></param>
  /// <returns></returns>
  /// <remarks>
  /// This function is intended for use with the standard Nucleus authorization policies and only checks the system admin
  /// policy and site admin policy.  This function checks the AuthorizeAttribute policy property only, it does not check the 
  /// AuthorizationSchemes or Roles properties. 
  /// </remarks>
  public static Boolean HasEditPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, ControlPanelExtensionDefinition controlPanelExtension, Type controllerType)
  {
    if (controllerType == null)
    {
      // if the controller class could not be loaded, suppress display
      return false;
    }

    System.Reflection.MemberInfo member = controllerType.GetMember(controlPanelExtension.EditAction).FirstOrDefault();
    if (member == null)
    {
      // if the edit method could not be loaded, suppress display
      return false;
    }

    AuthorizeAttribute[] authAttributes = member.GetCustomAttributes(typeof(AuthorizeAttribute), true) as AuthorizeAttribute[];
    if (authAttributes.Length == 0)
    {
      // if the edit action member does not have any AuthorizeAttributes, use the controller class AuthorizeAttributes
      authAttributes = controllerType.GetCustomAttributes(typeof(AuthorizeAttribute), true) as AuthorizeAttribute[];
    }

    if (authAttributes.Length == 0)
    {
      // If neither the controller or the edit action have any AuthorizeAttributes, there are no permissions set, so return true
      return true;
    }
    else
    {
      // Controller classes and actions can have multiple AuthorizeAttributes.  If they do, then the user must have ALL of the 
      // specified permissions.
      foreach (AuthorizeAttribute authAttribute in authAttributes)
      {
        if (!String.IsNullOrEmpty(authAttribute.Policy))
        {
          // Check permissions					
          switch (authAttribute.Policy)
          {
            case Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY:
              if (!user.IsSystemAdministrator()) return false;
              break;
            case Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY:
              if (site == null || !user.IsSiteAdmin(site)) return false;
              break;
          }
        }
      }

      return true;
    }
  }


  /// <summary>
  /// Returns a true/false value indicating whether the role has view rights for the page.
  /// </summary>
  /// <param name="role"></param>
  /// <param name="page"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this Role role, Page page)
  {
    foreach (Permission permission in page.Permissions)
    {
      if (permission.IsPageViewPermission() && permission.Role.Equals(role) && permission.IsAccessAllowed())
      {
        return true;
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the specified permission allows access and is not disabled.
  /// </summary>
  /// <param name="permission"></param>
  /// <returns></returns>
  public static Boolean IsAccessAllowed(this Permission permission)
  {
    return permission.AllowAccess && !permission.Role.Type.HasFlag(Role.RoleType.Disabled);
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has view rights for the module.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <param name="moduleInfo"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Page page, PageModule moduleInfo)
  {
    // system administrators and site administrators always have view permission
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    // for view permissions checking it is possible for a user to have page view permission but not have view permission for a specific module
    if (moduleInfo.InheritPagePermissions)
    {
      foreach (Permission permission in page.Permissions)
      {
        if (permission.IsPageViewPermission())
        {
          if (permission.IsValid(site, user))
          {
            return true;
          }
        }
      }
    }
    else
    {
      foreach (Permission permission in moduleInfo.Permissions)
      {
        if (permission.IsModuleViewPermission())
        {
          if (permission.IsValid(site, user))
          {
            return true;
          }
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has edit rights for the specified module.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="page"></param>
  /// <param name="moduleInfo"></param>
  /// <returns></returns>
  public static Boolean HasEditPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Page page, PageModule moduleInfo)
  {
    // system administrators and site administrators always have edit permission
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    // user who have page edit permissions always have module edit permissions for modules on the page
    foreach (Permission permission in page.Permissions)
    {
      if (permission.IsPageEditPermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    // only check module edit permissions if the module is not inheriting page permissions
    if (!moduleInfo.InheritPagePermissions)
    {
      foreach (Permission permission in moduleInfo.Permissions)
      {
        if (permission.IsModuleEditPermission())
        {
          if (permission.IsValid(site, user))
          {
            return true;
          }
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the role has view rights for the module.
  /// </summary>
  /// <param name="role"></param>
  /// <param name="moduleInfo"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this Role role, PageModule moduleInfo)
  {
    foreach (Permission permission in moduleInfo.Permissions)
    {
      if (permission.IsModuleViewPermission() && permission.Role.Equals(role) && permission.IsAccessAllowed())
      {
        return true;
      }
    }

    return false;
  }


  /// <summary>
  /// Returns a true/false value indicating whether the user has view rights for the folder.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Folder folder)
  {
    if (folder == null) return false;

    // system administrators and site administrators always have view permission
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    foreach (Permission permission in folder.Permissions)
    {
      if (permission.IsFolderViewPermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has browse rights for the folder.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  public static Boolean HasBrowsePermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Folder folder)
  {
    if (folder == null) return false;

    // system administrators and site administrators always have browse permission
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    foreach (Permission permission in folder.Permissions)
    {
      if (permission.IsFolderBrowsePermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the user has edit rights for the folder.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="site"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  public static Boolean HasEditPermission(this System.Security.Claims.ClaimsPrincipal user, Site site, Folder folder)
  {
    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }

    if (folder == null) return false;

    foreach (Permission permission in folder.Permissions)
    {

      if (permission.IsFolderEditPermission())
      {
        if (permission.IsValid(site, user))
        {
          return true;
        }
      }
    }

    return false;
  }

  /// <summary>
  /// Returns a true/false value indicating whether the role has view rights for the folder.
  /// </summary>
  /// <param name="role"></param>
  /// <param name="folder"></param>
  /// <returns></returns>
  public static Boolean HasViewPermission(this Role role, Folder folder)
  {
    if (folder == null) return false;

    foreach (Permission permission in folder.Permissions)
    {
      if (permission.IsFolderViewPermission() && permission.Role.Equals(role) && permission.IsAccessAllowed())
      {
        return true;
      }
    }

    return false;
  }
}

using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;
using System;
using System.Security.Claims;

namespace Nucleus.Modules.Forums;

public static class PermissionsCheckExtensions
{
  /// <summary>
  /// Return a value indicating whether the current user can approve a post in the specified <paramref name="forum"/>.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="forumsManager"></param>
  /// <param name="site"></param>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanApprovePost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    return forum.EffectiveSettings().Enabled &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_MODERATE);
  }
  
  /// <summary>
  /// Return a value indicating whether the current user can attach files to specified post/reply in a <paramref name="forum"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanAttach(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    // get the folder permissions
    //Abstractions.Models.FileSystem.Folder folder = await this.FileSystemManager.GetFolder(site, forum.EffectiveSettings().AttachmentsFolder.Id);
    Models.Settings settings = forum.EffectiveSettings();

    return
      settings.AllowAttachments &&
      settings.AttachmentsFolder != null &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_ATTACH_POST) &&
      user.HasEditPermission(site, settings.AttachmentsFolder);
  }

  /// <summary>
  /// Return a value indicating whether the current user can create a post in the specified <paramref name="forum"/>.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="forumsManager"></param>
  /// <param name="site"></param>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanCreatePost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    return forum.EffectiveSettings().Enabled &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_CREATE_POST);
  }

  /// <summary>
  /// Return a value indicating whether the current user can delete the specified <paramref name="post"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <param name="post"></param>
  /// <returns></returns>
  public static Boolean CanDeletePost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum, Models.Post post)
  {
    if (!forum.EffectiveSettings().Enabled) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }
    else
    {
      if (forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_DELETE_POST))
      {
        return (post.AddedBy == user.GetUserId() || forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_MODERATE));
      }
    }

    return false;
  }

  /// <summary>
  /// Return a value indicating whether the current user can delete the <paramref name="reply"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <param name="reply"></param>
  /// <returns></returns>
  public static Boolean CanDeleteReply(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum, Models.Reply reply)
  {
    if (!forum.EffectiveSettings().Enabled) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }
    else
    {
      if (forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_DELETE_POST))
      {
        // the user can delete a reply if they have "forum moderate" permissions, or if they are the reply author
        return (reply.AddedBy == user.GetUserId() || forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_MODERATE));
      }
    }

    return false;
  }

  /// <summary>
  /// Return a value indicating whether the current user can edit a post.
  /// </summary>
  /// <param name="forum"></param>
  /// <param name="post"></param>
  /// <returns></returns>
  /// <remarks>
  /// System administrators and site administrators can always edit posts.  Other users can edit posts if they have "forum post edit" permissions
  /// and are the post author.
  /// </remarks>
  public static Boolean CanEditPost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum, Models.Post post)
  {
    if (!forum.EffectiveSettings().Enabled) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }
    else
    {
      if (forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
      {
        return (post.AddedBy == user.GetUserId() || forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_MODERATE));
      }
    }

    return false;
  }

  /// <summary>
  /// Return a value indicating whether the current user can edit the <paramref name="reply"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <param name="reply"></param>
  /// <returns></returns>
  public static Boolean CanEditReply(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum, Models.Reply reply)
  {
    if (!forum.EffectiveSettings().Enabled) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }
    else
    {
      if (forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
      {
        // the user can edit the reply if they have "forum moderate" permissions, or if they are the reply author
        return (reply.AddedBy == user.GetUserId() || forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_MODERATE));
      }
    }

    return false;
  }

  /// <summary>
  /// Return a value indicating whether the current user can lock specified post in a <paramref name="forum"/>.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="forumsManager"></param>
  /// <param name="site"></param>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanLockPost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    return forum.EffectiveSettings().Enabled &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST);
  }

  /// <summary>
  /// Return a value indicating whether the current user can pin specified post in a <paramref name="forum"/>.
  /// </summary>
  /// <param name="user"></param>
  /// <param name="forumsManager"></param>
  /// <param name="site"></param>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanPinPost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    return forum.EffectiveSettings().Enabled &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_PIN_POST);
  }

  /// <summary>
  /// Return a value indicating whether the current user can edit a <paramref name="post"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <param name="post"></param>
  /// <returns></returns>
  /// <remarks>
  /// System administrators and site administrators can always edit posts.  Other users can edit posts if they have "reply" permissions.
  /// The post author can always reply to their own post.
  /// </remarks>
  public static Boolean CanReplyPost(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum, Models.Post post)
  {
    if (!forum.EffectiveSettings().Enabled) return false;

    if (user.IsSystemAdministrator() || user.IsSiteAdmin(site))
    {
      return true;
    }
    else
    {
      return (post.AddedBy == user.GetUserId()) || (forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_REPLY_POST));
    }
  }

  /// <summary>
  /// Return a value indicating whether the current user can subscribe to the specified <paramref name="forum"/>.
  /// </summary>
  /// <param name="forum"></param>
  /// <returns></returns>
  public static Boolean CanSubscribe(this ClaimsPrincipal user, ForumsManager forumsManager, Site site, Models.Forum forum)
  {
    return forum.EffectiveSettings().Enabled &&
      forumsManager.CheckPermission(site, user, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE);
  }
}

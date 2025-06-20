using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Managers;
using Nucleus.Extensions.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Modules.Forums.Models;
using Nucleus.Extensions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Nucleus.Modules.Forums.Controllers;

[Extension("Forums")]
public class ForumsController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }
  private GroupsManager GroupsManager { get; }
  private ForumsManager ForumsManager { get; }
  private IMailTemplateManager MailTemplateManager { get; }
  private IRoleManager RoleManager { get; }
  private IFileSystemManager FileSystemManager { get; }

  internal const string MANAGE_SUBSCRIPTIONS_PATH = "manage-subscriptions";

  public ForumsController(Context Context, IPageModuleManager pageModuleManager, GroupsManager groupsManager, ForumsManager forumsManager, IMailTemplateManager mailTemplateManager, IRoleManager roleManager, IFileSystemManager fileSystemManager)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
    this.GroupsManager = groupsManager;
    this.ForumsManager = forumsManager;
    this.MailTemplateManager = mailTemplateManager;
    this.RoleManager = roleManager;
    this.FileSystemManager = fileSystemManager;
  }

  [HttpGet]
  public async Task<ActionResult> Index()
  {
    if (!this.Context.LocalPath.HasValue)
    {
      try
      {
        // display forum table of contents
        return View("ListForums", await BuildListForumsViewModel());
      }
      catch (UnauthorizedAccessException)
      {
        return Forbid();
      }
    }
    else
    {
      if (this.Context.LocalPath.Segments.FirstOrDefault().Equals(MANAGE_SUBSCRIPTIONS_PATH, StringComparison.OrdinalIgnoreCase))
      {
        return View("ManageSubscriptions", await BuildManageSubscriptionsViewModel());
      }

      Guid? forumId = await this.GroupsManager.FindForum(this.Context.Module, this.Context.LocalPath.Segments[0]);

      if (forumId.HasValue)
      {
        Models.Forum forum = await this.ForumsManager.Get(forumId.Value);

        if (forum != null)
        {
          if (this.Context.LocalPath.Segments.Length > 1)
          {
            return await ViewPost(Guid.Parse(this.Context.LocalPath.Segments[1]));
          }
          else
          {
            return await BuildViewForumView(new() { Forum = forum });
          }
        }
      }

      return NotFound();
    }
  }

  /// <summary>
  /// Display the "manage subscriptions" view.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> ManageSubscriptions()
  {
    if (User.Identity.IsAuthenticated)
    {
      if (User.IsApproved() && User.IsVerified())
      {
        return View("ManageSubscriptions", await BuildManageSubscriptionsViewModel());
      }
      else
      {
        return Forbid();
      }
    }
    else
    {
      // if the user is not authenticated, redirect to the login page. This endpoint is often a link in a notification email.
      return Unauthorized();
    }
  }

  [HttpPost]
  public async Task<ActionResult> ViewForum(ViewModels.ViewForum viewModel)
  {
    return await BuildViewForumView(viewModel);
  }

  private async Task<ActionResult> BuildViewForumView(ViewModels.ViewForum viewModel)
  {
    try
    {
      return View("ViewForum", await BuildViewForumViewModel(viewModel));
    }
    catch (UnauthorizedAccessException)
    {
      return Forbid();
    }
  }

  /// <summary>
  /// Display the "add post" view for the specified forum.
  /// </summary>
  /// <param name="forumId"></param>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> AddPost(Guid forumId)
  {
    ViewModels.ViewForumPost viewModel = await BuildPostViewModel(forumId, Guid.Empty, false);

    if (HttpContext.User.CanCreatePost(this.ForumsManager, this.Context.Site, viewModel.Forum)) //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_CREATE_POST))
    {
      return View("EditPost", viewModel);
    }
    else
    {
      return Forbid();
    }
  }

  /// <summary>
  /// Display the "edit post" view for the specified forum post.
  /// </summary>
  /// <param name="id"></param>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> EditPost(Guid id)
  {
    ViewModels.ViewForumPost viewModel = await BuildPostViewModel(Guid.Empty, id, false);

    if (viewModel.CanEditPost)
    {
      return View("EditPost", viewModel);
    }
    else
    {
      return Forbid();
    }
  }

  [HttpPost]
  public async Task<ActionResult> AddPostAttachment(ViewModels.ViewForumPost viewModel, [FromForm] IFormFile mediaFile)
  {
    if (mediaFile != null)
    {
      viewModel.Forum = await this.ForumsManager.Get(viewModel.Forum.Id);

      viewModel.Forum.EffectiveSettings().AttachmentsFolder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Id);

      if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_ATTACH_POST))
      {
        using (System.IO.Stream fileStream = mediaFile.OpenReadStream())
        {
          Models.Attachment attachment = new()
          {
            File = await this.FileSystemManager.SaveFile(this.Context.Site, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Provider, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Path, mediaFile.FileName, fileStream, false)
          };

          viewModel.Post.Attachments.Add(attachment);
        }
      }
      else
      {
        return Forbid();
      }
    }
    else
    {
      return BadRequest();
    }

    return View("EditPost", await BuildPostViewModel(viewModel, true));
  }

  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic
  public async Task<ActionResult> DeletePostAttachment(ViewModels.ViewForumPost viewModel, Guid id)
  {
    viewModel.Forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
    {
      return Forbid();
    }

    Models.Attachment attachment = viewModel.Post.Attachments
      .Where(attachment => attachment.Id == id)
      .FirstOrDefault();

    if (attachment != null)
    {
      viewModel.Post.Attachments.Remove(attachment);

      // if the attachment was added and removed (without being saved), delete the file.  if the attachment has an ID, it has been saved before
      // and the file will be deleted when the user saves their edits.
      if (attachment.Id == Guid.Empty)
      {
        // delete the file
        await this.FileSystemManager.DeleteFile(this.Context.Site, await this.FileSystemManager.GetFile(this.Context.Site, attachment.File.Id));
      }
    }
    else
    {
      return BadRequest();
    }

    ModelState.RemoveAll<ViewModels.ViewForumPost>(viewModel => viewModel.Post.Attachments);
    
    viewModel = await BuildPostViewModel(viewModel, false);

    return View("EditPost", viewModel);
  }

  /// <summary>
  /// Save a file/attachment, assigned to a forum post reply.
  /// </summary>
  /// <param name="viewModel"></param>
  /// <param name="mediaFile"></param>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> AddReplyAttachment(ViewModels.ReplyForumPost viewModel, [FromForm] IFormFile mediaFile)
  {
    if (mediaFile != null)
    {
      viewModel.Forum = await this.ForumsManager.Get(viewModel.Forum.Id);
      Abstractions.Models.FileSystem.Folder attachmentsFolder = viewModel.Forum.EffectiveSettings().AttachmentsFolder;
      if (attachmentsFolder == null)
      {
        return BadRequest("The attachments folder is not configured for this forum.");
      }

      viewModel.Forum.EffectiveSettings().AttachmentsFolder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Id);
      using (System.IO.Stream fileStream = mediaFile.OpenReadStream())
      {
        Models.Attachment attachment = new()
        {
          File = await this.FileSystemManager.SaveFile(this.Context.Site, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Provider, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Path, mediaFile.FileName, fileStream, false)
        };

        viewModel.Reply.Attachments.Add(attachment);
      }
    }
    else
    {
      return BadRequest();
    }

    return View("ReplyPost", await BuildReplyPostViewModel(viewModel, viewModel.Post.Id, viewModel.Reply.ReplyTo?.Id, viewModel.Reply.Id));
  }

  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic
  public async Task<ActionResult> DeleteReplyAttachment(ViewModels.ReplyForumPost viewModel, Guid id)
  {
    viewModel.Forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
    {
      return Forbid();
    }

    Models.Attachment attachment = viewModel.Reply.Attachments.Where(attachment => attachment.Id == id).FirstOrDefault();
    if (attachment != null)
    {
      viewModel.Reply.Attachments.Remove(attachment);

      // if the attachment was added and removed (without being saved), delete the file.  if the attachment has an ID, it has been saved before
      // and the file will be deleted when the user saves their edits.
      if (attachment.Id == Guid.Empty)
      {
        // delete the file
        await this.FileSystemManager.DeleteFile(this.Context.Site, await this.FileSystemManager.GetFile(this.Context.Site, attachment.File.Id));
      }
    }
    else
    {
      return BadRequest();
    }

    return View("ReplyPost", await BuildReplyPostViewModel(viewModel, viewModel.Post.Id, viewModel.Reply.ReplyTo?.Id, viewModel.Reply.Id));
  }

  [HttpGet]
  public async Task<ActionResult> ViewPost(Guid id)
  {
    ViewModels.ViewForumPost viewModel = await BuildPostViewModel(Guid.Empty, id, true);

    if (viewModel.Forum != null && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_VIEW))
    {
      await this.ForumsManager.SavePostTracking(viewModel.Post, HttpContext.User);
      return View("ViewPost", viewModel);
    }
    else
    {
      return Forbid();
    }
  }

  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic
  public async Task<ActionResult> SaveForumPost(ViewModels.ViewForumPost viewModel)
  {
    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      //if (!this.CanCreatePost(forum))  //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_CREATE_POST))
      if (!HttpContext.User.CanCreatePost(this.ForumsManager, this.Context.Site, forum))  //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_CREATE_POST))
      {
        return Forbid();
      }
    }
    else if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
    {
      return Forbid();
    }

    // make sure that pinned, locked status hasn't been set by users who don't have rights
    //if (!this.CanPinPost(forum)) //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_PIN_POST))
    if (!HttpContext.User.CanPinPost(this.ForumsManager, this.Context.Site, forum)) //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_PIN_POST))
    {
      if (viewModel.Post.IsPinned)
      {
        return Forbid();
      }
    }

    //if (!this.CanLockPost(forum))  //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST))
    if (!HttpContext.User.CanLockPost(this.ForumsManager, this.Context.Site, forum))  //this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST))
    {
      if (viewModel.Post.IsLocked)
      {
        return Forbid();
      }
    }

    await this.ForumsManager.SavePost(this.Context.Site, User, forum, viewModel.Post);
    await this.ForumsManager.SavePostTracking(viewModel.Post, HttpContext.User);

    //if (this.CanSubscribe(forum)) // this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    if (HttpContext.User.CanSubscribe(this.ForumsManager, this.Context.Site, forum)) // this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      // automatically subscribe the user to the post if the user is not subscribed to the post's forum or forum group
      if ((await this.ForumsManager.GetSubscription(forum.Group, User)) == null && (await this.ForumsManager.GetSubscription(forum, User)) == null)
      {
        await this.ForumsManager.Subscribe(viewModel.Post, HttpContext.User);
      }
    }

    return await BuildViewForumView(new()
    {
      Forum = forum
    });

  }

  [HttpPost]
  public async Task<ActionResult> SetForumPostStatus(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
    {
      return Forbid();
    }

    await this.ForumsManager.SetForumPostStatus(viewModel.Post, viewModel.Post.Status);

    return View("ViewPost", await BuildPostViewModel(viewModel.Forum.Id, viewModel.Post.Id, true));
  }

  [HttpPost]
  public async Task<ActionResult> SubscribeForum(ViewModels.ViewForum viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      // subscribe to the forum 
      await this.ForumsManager.Subscribe(forum, HttpContext.User);
    }
    else
    {
      return Forbid();
    }

    return await BuildViewForumView(viewModel);
  }


  [HttpPost]
  public async Task<ActionResult> UnSubscribeForum(ViewModels.ViewForum viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    // Unsubscribe from the forum 
    await this.ForumsManager.UnSubscribe(forum, HttpContext.User);

    return await BuildViewForumView(viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> ManageSubscribeForumGroup(Guid groupId)
  {
    Models.Group group = await this.GroupsManager.Get(groupId);

    if (this.GroupsManager.CheckPermission(this.Context.Site, HttpContext.User, group, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      // subscribe to the forum 
      await this.ForumsManager.Subscribe(group, HttpContext.User);
    }
    else
    {
      return Forbid();
    }

    return await ManageSubscriptions();
  }

  [HttpPost]
  public async Task<ActionResult> ManageSubscribeSetForumGroupFrequency(Guid id, NotificationFrequency notificationFrequency)
  {
    Models.Group group = await this.GroupsManager.Get(id);
    if (this.GroupsManager.CheckPermission(this.Context.Site, HttpContext.User, group, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      await this.ForumsManager.UpdateNotificationFrequency(group, HttpContext.User, notificationFrequency);
    }
    else
    {
      return Forbid();
    }

    return await ManageSubscriptions();
  }

  [HttpPost]
  public async Task<ActionResult> ManageUnSubscribeForumGroup(Guid groupId)
  {
    Models.Group group = await this.GroupsManager.Get(groupId);

    // Unsubscribe from the forum 
    await this.ForumsManager.UnSubscribe(group, HttpContext.User);

    return View("ManageSubscriptions", await BuildManageSubscriptionsViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> ManageUnSubscribeForum(Guid forumId)
  {
    Models.Forum forum = await this.ForumsManager.Get(forumId);

    // Unsubscribe from the forum 
    await this.ForumsManager.UnSubscribe(forum, HttpContext.User);

    return View("ManageSubscriptions", await BuildManageSubscriptionsViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> ManageSubscribeForum(Guid forumId)
  {
    Models.Forum forum = await this.ForumsManager.Get(forumId);

    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      // subscribe to the forum 
      await this.ForumsManager.Subscribe(forum, HttpContext.User);
    }
    else
    {
      return Forbid();
    }

    return await ManageSubscriptions();
  }

  [HttpPost]
  public async Task<ActionResult> ManageSubscribeSetForumFrequency(Guid id, NotificationFrequency notificationFrequency)
  {
    Models.Forum forum = await this.ForumsManager.Get(id);
    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      await this.ForumsManager.UpdateNotificationFrequency(forum, HttpContext.User, notificationFrequency);
    }
    else
    {
      return Forbid();
    }

    return await ManageSubscriptions();
  }


  [HttpPost]
  public async Task<ActionResult> SubscribePost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      // subscribe to the forum post
      await this.ForumsManager.Subscribe(viewModel.Post, HttpContext.User);
    }
    else
    {
      return Forbid();
    }

    return await ViewPost(viewModel.Post.Id);
  }

  [HttpPost]
  public async Task<ActionResult> UnSubscribePost(ViewModels.ViewForumPost viewModel)
  {
    // Unsubscribe from the forum post
    await this.ForumsManager.UnSubscribe(viewModel.Post, HttpContext.User);

    return await ViewPost(viewModel.Post.Id);
  }

  [HttpPost]
  public async Task<ActionResult> ManageUnSubscribeForumPost(Guid forumPostId)
  {
    Post post = await this.ForumsManager.GetForumPost(forumPostId);

    // Unsubscribe from the forum post
    await this.ForumsManager.UnSubscribe(post, HttpContext.User);

    return View("ManageSubscriptions", await BuildManageSubscriptionsViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> ApproveForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.ApproveForumPost(viewModel.Post, true);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }


  [HttpPost]
  public async Task<ActionResult> RejectForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.RejectForumPost(forum, viewModel.Post);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }

  [HttpPost]
  public async Task<ActionResult> PinForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_PIN_POST))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.PinForumPost(viewModel.Post, true);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }

  [HttpPost]
  public async Task<ActionResult> UnPinForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_PIN_POST))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.PinForumPost(viewModel.Post, false);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }

  [HttpPost]
  public async Task<ActionResult> LockForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.LockForumPost(viewModel.Post, true);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }

  [HttpPost]
  public async Task<ActionResult> UnlockForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.LockForumPost(viewModel.Post, false);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }

  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic

  public async Task<ActionResult> DeleteForumPost(ViewModels.ViewForumPost viewModel)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_DELETE_POST))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.DeleteForumPost(forum, viewModel.Post);

    return await BuildViewForumView(new()
    {
      Forum = forum
    });
  }


  [HttpGet]
  public async Task<ActionResult> ReplyPost(Guid id, Guid replyToId)
  {
    ViewModels.ReplyForumPost viewModel = await BuildReplyPostViewModel(new(), id, replyToId, Guid.Empty);

    if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_REPLY_POST))
    {
      return Forbid();
    }

    return View("ReplyPost", viewModel);
  }

  [HttpGet]
  public async Task<ActionResult> EditForumPostReply(Guid postId, Guid replyId)
  {
    ViewModels.ReplyForumPost viewModel = await BuildReplyPostViewModel(new(), postId, Guid.Empty, replyId);

    if (!(this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_REPLY_POST)) && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_EDIT_POST))
    {
      return Forbid();
    }

    return View("ReplyPost", viewModel);
  }

  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic
  public async Task<ActionResult> SaveForumPostReply(ViewModels.ReplyForumPost viewModel)
  {
    // Remove modelstate for properties which are not validated for replies
    ModelState.RemovePrefix("Forum");
    ModelState.RemovePrefix("Post");
    ModelState.RemovePrefix("Reply.Id");
    ModelState.RemovePrefix("Reply.ReplyTo");

    if (!ModelState.IsValid)
    {
      return BadRequest(ModelState);
    }

    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);
    Models.Post post = await this.ForumsManager.GetForumPost(viewModel.Post.Id);

    if (!this.ForumsManager.CheckPermission(this.Context.Site, User, forum, ForumsManager.PermissionScopes.FORUM_REPLY_POST))
    {
      return Forbid();
    }

    await this.ForumsManager.SavePostReply(this.Context.Site, User, post, viewModel.Reply);

    // automatically subscribe the user to the post if the user is not subscribed to the post's forum or forum group
    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE))
    {
      if ((await this.ForumsManager.GetSubscription(forum.Group, User)) == null && (await this.ForumsManager.GetSubscription(forum, User)) == null)
      {
        await this.ForumsManager.Subscribe(post, User);
      }
    }
    return await ViewPost(post.Id);
  }

  [HttpPost]
  public async Task<ActionResult> ApproveForumPostReply(ViewModels.ViewForumPost viewModel, Guid replyId)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);
    Models.Reply reply = await this.ForumsManager.GetForumPostReply(replyId);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.ApproveForumPostReply(reply, true);

    return await ViewPost(viewModel.Post.Id);
  }


  [HttpPost]
  public async Task<ActionResult> RejectForumPostReply(ViewModels.ViewForumPost viewModel, Guid replyId)
  {
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);
    Models.Reply reply = await this.ForumsManager.GetForumPostReply(replyId);

    if (viewModel.Post.Id == Guid.Empty)
    {
      if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE))
      {
        return Forbid();
      }
    }

    await this.ForumsManager.RejectForumPostReply(reply);

    return await ViewPost(viewModel.Post.Id);
  }


  [HttpPost]
  [AllowAnonymous]  // permissions checks are done in application logic
  public async Task<ActionResult> DeleteForumPostReply(Guid replyId)
  {
    Models.Reply reply = await this.ForumsManager.GetForumPostReply(replyId);

    if (reply == null)
    {
      return BadRequest();
    }

    Models.Post post = await this.ForumsManager.GetForumPost(reply.Post.Id);

    if (post == null)
    {
      return BadRequest();
    }

    Models.Forum forum = await this.ForumsManager.Get(post.ForumId);

    if (forum == null)
    {
      return BadRequest();
    }

    if (!this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_REPLY_POST))
    {
      return Forbid();
    }

    await this.ForumsManager.DeletePostReply(forum, reply);

    return await ViewPost(post.Id);
  }

  /// <summary>
  /// Create a "list forums" viewmodel and populate it
  /// </summary>
  /// <returns></returns>
  private async Task<ViewModels.ListForums> BuildListForumsViewModel()
  {
    ViewModels.ListForums viewModel = new();

    List<Models.Group> groups = [];

    foreach (Models.Group group in await this.GroupsManager.List(this.Context.Module))
    {
      List<Models.Forum> forums = [];

      foreach (Models.Forum forum in await this.ForumsManager.List(group))
      {
        // only add forums if the user has view rights
        if (forum.EffectiveSettings().Visible)
        {
          if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_VIEW))
          {
            forums.Add(forum);
          }
        }
      }

      if (forums.Count > 0)
      {
        // Create a copy of the group so that we can add forums to it without modifying the original group object
        // only add forums that the user has view rights to
        Group groupCopy = group.Copy<Group>();

        groupCopy.Forums = forums;
        groups.Add(groupCopy);
      }
    }

    viewModel.Page = this.Context.Page;
    viewModel.Groups = groups;

    return viewModel;
  }

  /// <summary>
  /// Create a "view forum" viewmodel and populate it
  /// </summary>
  /// <returns></returns>
  private async Task<ViewModels.ViewForum> BuildViewForumViewModel(ViewModels.ViewForum viewModel) //(Guid forumId, Nucleus.Abstractions.Models.Paging.PagingSettings pagingSettings, string sortKey, Boolean descending)
  {
    if (viewModel == null)
    {
      viewModel = new();
    }

    viewModel.Page = this.Context.Page;

    // get a fully-populated forum object
    Models.Forum forum = await this.ForumsManager.Get(viewModel.Forum.Id);

    if (forum != null)
    {
      if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_VIEW))
      {
        viewModel.Forum = forum;

        Boolean canModerate = this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE);
        viewModel.Posts = await this.ForumsManager.ListPosts
        (
          forum,
          HttpContext.User,
          viewModel.Posts,
          canModerate ? Models.FlagStates.IsAny : Models.FlagStates.IsTrue,
          viewModel.SortKey,
          viewModel.SortDescending
        );

        viewModel.IsSubscribedToForumGroup = (await this.ForumsManager.GetSubscription(viewModel.Forum.Group, User)) != null;

        viewModel.Subscription = await this.ForumsManager.GetSubscription(forum, HttpContext.User);
        viewModel.CanPost = HttpContext.User.CanCreatePost(this.ForumsManager, this.Context.Site, forum); //forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_CREATE_POST);
        viewModel.CanSubscribe = HttpContext.User.CanSubscribe(this.ForumsManager, this.Context.Site, forum);
      }
      else
      {
        throw new UnauthorizedAccessException();
      }
    }

    return viewModel;
  }

  /// <summary>
  /// Create a "view post" viewmodel and populate it
  /// </summary>
  /// <returns></returns>
  private async Task<ViewModels.ViewForumPost> BuildPostViewModel(Guid forumId, Guid forumPostId, Boolean readReplies)
  {
    Models.Forum forum;
    Models.Post post;
    Models.PostSubscription subscription;

    if (forumPostId != Guid.Empty)
    {
      post = await this.ForumsManager.GetForumPost(forumPostId);
      if (post == null)
      {
        throw new InvalidOperationException($"Invalid Forum Post Id: '{forumPostId}'");
      }
      forum = await this.ForumsManager.Get(post.ForumId);
      subscription = await this.ForumsManager.GetSubscription(post, HttpContext.User);
    }
    else
    {
      forum = await this.ForumsManager.Get(forumId);
      if (forum == null)
      {
        throw new InvalidOperationException($"Invalid Forum Id: '{forumId}'");
      }
      post = new();
      subscription = null;
    }

    // Check forum (view) permissions			
    if (forum != null)
    {
      if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_VIEW))
      {        
        return await BuildPostViewModel(new ViewModels.ViewForumPost
        {
          Forum = forum,
          Post = post,
          Subscription = subscription,
          Page = this.Context.Page,
          AttachmentsFolder = forum.EffectiveSettings().AttachmentsFolder
        }, readReplies);
      }
    }

    // if permission check failed, return an empty viewmodel to prevent successful editing
    return new();
  }

  private async Task<ViewModels.ViewForumPost> BuildPostViewModel(ViewModels.ViewForumPost viewModel, Boolean readReplies)
  {
    viewModel.Page = this.Context.Page;

    if (viewModel.Post != null)
    {
      // the data provider only populates some properties for attachments, get full File object(s)
      foreach (Models.Attachment attachment in viewModel.Post.Attachments.Where(attachment => attachment.File?.Id != null))
      {
        attachment.File = await this.FileSystemManager.GetFile(this.Context.Site, attachment.File.Id);
      }
    }

    viewModel.IsSubscribedToForum = await this.ForumsManager.GetSubscription(viewModel.Forum.Group, User) != null || await this.ForumsManager.GetSubscription(viewModel.Forum, User) != null;

    viewModel.CanEditPost = HttpContext.User.CanEditPost(this.ForumsManager, this.Context.Site, viewModel.Forum, viewModel.Post);
    viewModel.CanReply = HttpContext.User.CanReplyPost(this.ForumsManager, this.Context.Site, viewModel.Forum, viewModel.Post);
    viewModel.CanAttach = HttpContext.User.CanAttach(this.ForumsManager, this.Context.Site, viewModel.Forum);// viewModel.Forum.EffectiveSettings().AllowAttachments && viewModel.Forum.EffectiveSettings().AttachmentsFolder != null && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_ATTACH_POST);
    viewModel.CanPinPost = HttpContext.User.CanPinPost(this.ForumsManager, this.Context.Site, viewModel.Forum); // viewModel.Forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_PIN_POST);
    viewModel.CanLockPost = HttpContext.User.CanLockPost(this.ForumsManager, this.Context.Site, viewModel.Forum); // viewModel.Forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_LOCK_POST);
    viewModel.CanDeletePost = HttpContext.User.CanDeletePost(this.ForumsManager, this.Context.Site, viewModel.Forum, viewModel.Post);
    viewModel.CanSubscribe = HttpContext.User.CanSubscribe(this.ForumsManager, this.Context.Site, viewModel.Forum); //viewModel.Forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE);
    viewModel.CanApprovePost = HttpContext.User.CanApprovePost(this.ForumsManager, this.Context.Site, viewModel.Forum); //viewModel.Forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, viewModel.Forum, ForumsManager.PermissionScopes.FORUM_MODERATE);
    viewModel.Replies = readReplies ? await ListReplies(viewModel.Forum, viewModel.Post) : [];
    viewModel.AttachmentsFolder = viewModel.Forum.EffectiveSettings().AttachmentsFolder;

    if (viewModel.Replies != null)
    {
      foreach (Reply reply in viewModel.Replies)
      {
        reply.CanEditReply = HttpContext.User.CanEditReply(this.ForumsManager, this.Context.Site, viewModel.Forum, reply);
        reply.CanDeleteReply = HttpContext.User.CanEditReply(this.ForumsManager, this.Context.Site, viewModel.Forum, reply);
      }
      viewModel.Replies = SortReplies(viewModel.Replies);
    }
    return viewModel;
  }

  /// <summary>
  /// Return a list of replies sorted by posted date and reply-to
  /// </summary>
  /// <param name="source"></param>
  /// <returns></returns>
  private static List<Reply> SortReplies(IList<Reply> source)
  {
    List<Reply> results = [];

    // items are removed from source when they are added to results, so this loop is complete when there are no more items in source
    while (source.Any())
    {
      // move the first reply to the result list
      Reply thisReply = source.First();
      results.Add(thisReply);
      source.Remove(thisReply);

      // move all replies which are replies-to-this-reply to the result list (recursively)
      results.AddRange(GetChildReplies(source, thisReply.Id, 1));
    }

    return results;
  }

  /// <summary>
  /// Move replies which are replies to the reply specified by <paramref name="rootReplyId"/> from the source list to the results list (recursively).
  /// </summary>
  /// <param name="source"></param>
  /// <param name="rootReplyId"></param>
  /// <returns></returns>
  private static List<Reply> GetChildReplies(IList<Reply> source, Guid rootReplyId, int level)
  {
    List<Reply> results = [];

    // prevent infinite recursion in case database entries have incorrect replyTo data.  If this happens, the replies won't be sorted so
    // that replies-to-replies appear after their "parent" reply, but will still appear in regular date order
    if (level <= ViewModels.ReplyForumPost.MAX_LEVELS)
    {
      foreach (Reply childReply in source.Where(reply => reply.ReplyTo?.Id == rootReplyId).ToList())
      {
        childReply.Level = level;
        results.Add(childReply);
        source.Remove(childReply);

        // move all replies which are replies-to-this-reply to the result list
        results.AddRange(GetChildReplies(source, childReply.Id, level + 1));
      }
    }

    return results;
  }


  private async Task<IList<Models.Reply>> ListReplies(Models.Forum forum, Models.Post post)
  {
    IList<Models.Reply> results;

    if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_MODERATE))
    {
      results = await this.ForumsManager.ListPostReplies(this.Context.Site, post, HttpContext.User, Models.FlagStates.IsAny);
    }
    else
    {
      results = await this.ForumsManager.ListPostReplies(this.Context.Site, post, HttpContext.User, Models.FlagStates.IsTrue);
    }

    foreach (Models.Reply reply in results)
    {
      if (reply != null)
      {
        // the data provider only populates the Id property for attachments, get full File object(s)
        foreach (Models.Attachment attachment in reply.Attachments.Where(attachment => attachment.File?.Id != null))
        {
          attachment.File = await this.FileSystemManager.GetFile(this.Context.Site, attachment.File.Id);
        }
      }
    }

    return results;
  }

  /// <summary>
  /// Create a "reply post" viewmodel and populate it
  /// </summary>
  /// <returns></returns>
  private async Task<ViewModels.ReplyForumPost> BuildReplyPostViewModel(ViewModels.ReplyForumPost viewModel, Guid forumPostId, Guid? replyToId, Guid replyId)
  {
    Models.Post post = await this.ForumsManager.GetForumPost(forumPostId);
    Models.Forum forum = await this.ForumsManager.Get(post.ForumId);
    Models.Reply reply = viewModel?.Reply;

    if (replyId != Guid.Empty && reply == null)
    {
      reply = await this.ForumsManager.GetForumPostReply(replyId);
    }

    if (reply != null)
    {
      // the data provider only populates the Id property for attachments, get full File object(s)
      foreach (Models.Attachment attachment in reply.Attachments)
      {
        attachment.File = await this.FileSystemManager.GetFile(this.Context.Site, attachment.File.Id);
      }
    }

    if (reply == null)
    {
      reply = new()
      {
        ReplyTo = replyToId == null ? null : await this.ForumsManager.GetForumPostReply(replyToId.Value)
      };
      //if (replyToId != null)
      //{
      //  reply.ReplyTo = await this.ForumsManager.GetForumPostReply(replyToId.Value);
      //}
    }

    // Check forum (view) permissions			
    if (forum != null && forum.EffectiveSettings().Enabled)
    {
      if (this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_VIEW))
      {

        //viewModel.Forum.EffectiveSettings().AttachmentsFolder = await this.FileSystemManager.GetFolder(this.Context.Site, viewModel.Forum.EffectiveSettings().AttachmentsFolder.Id);

        return new ViewModels.ReplyForumPost
        {
          Page = this.Context.Page,
          Forum = forum,
          Post = post,
          Reply = reply,            
          CanAttach = HttpContext.User.CanAttach(this.ForumsManager, this.Context.Site, forum),
          CanSubscribe = HttpContext.User.CanSubscribe(this.ForumsManager, this.Context.Site, forum), // forum.EffectiveSettings().Enabled && this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE),
          AttachmentsFolder = forum.EffectiveSettings().AttachmentsFolder
        };
      }
    }

    // if permission check failed, return an empty viewmodel to prevent successful editing
    return new();
  }

  private async Task<ViewModels.ManageSubscriptions> BuildManageSubscriptionsViewModel()
  {
    ViewModels.ManageSubscriptions manageSubscriptions = new();

    string emailAddress = User.GetUserClaim<string>(System.Security.Claims.ClaimTypes.Email);

    if (String.IsNullOrEmpty(emailAddress))
    {
      manageSubscriptions.CanSubscribe = false;
    }
    else
    {
      manageSubscriptions.Subscriptions = await this.ForumsManager.GetUserSubscriptions(User);
      IEnumerable<Group> groups = await this.GroupsManager.List(this.Context.Module);

      // display groups if the group is enabled and the user has permission to subscribe to it
      manageSubscriptions.Groups = groups
        .Where(group => group.Settings.Enabled && this.GroupsManager.CheckPermission(this.Context.Site, HttpContext.User, group, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE));

      List<Forum> forums = [];

      foreach (Group group in groups)
      {
        List<Forum> groupForums = await this.ForumsManager.List(group);
        group.Forums = groupForums.Where(forum => forum.EffectiveSettings().Enabled).ToList();

        // display forums if the forum is enabled, the user has permission to subscribe to the forum AND the user is not subscribed to the forum's group,
        // or is already subscribed to the forum 
        forums.AddRange(groupForums
          .Where(forum =>
            forum.EffectiveSettings().Enabled &&
            this.ForumsManager.CheckPermission(this.Context.Site, HttpContext.User, forum, ForumsManager.PermissionScopes.FORUM_SUBSCRIBE) &&
            (
              !manageSubscriptions.Subscriptions.GroupSubscriptions.Select(subscription => subscription.Group.Id).Contains(group.Id) ||
              manageSubscriptions.Subscriptions.ForumSubscriptions.Select(subscription => subscription.Forum.Id).Contains(forum.Id)
            )
          ));
      }

      manageSubscriptions.Forums = forums;
    }

    return manageSubscriptions;
  }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Mail;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.Mail;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.Excel;
using Nucleus.Extensions.Logging;
using Nucleus.ViewFeatures;
using System.Security.Claims;

namespace Nucleus.Web.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SITE_ADMIN_POLICY)]
public class UsersController : Controller
{
  private ILogger<UsersController> Logger { get; }
  private IUserManager UserManager { get; }
  private IRoleManager RoleManager { get; }
  private PasswordOptions PasswordOptions { get; }
  private IMailTemplateManager MailTemplateManager { get; }
  private IMailClientFactory MailClientFactory { get; }
  private IPageManager PageManager { get; }
  private IListManager ListManager { get; }
  private ISiteManager SiteManager { get; }

  private Context Context { get; }

  public UsersController(Context context, ILogger<UsersController> logger, IUserManager userManager, ISiteManager siteManager, IRoleManager roleManager, IPageManager pageManager, IListManager listManager, IMailTemplateManager mailTemplateManager, IMailClientFactory mailClientFactory, IOptions<PasswordOptions> passwordOptions)
  {
    this.Context = context;
    this.Logger = logger;
    this.SiteManager = siteManager;
    this.RoleManager = roleManager;
    this.UserManager = userManager;
    this.PageManager = pageManager;
    this.ListManager = listManager;
    this.MailTemplateManager = mailTemplateManager;
    this.MailClientFactory = mailClientFactory;
    this.PasswordOptions = passwordOptions.Value;
  }

  /// <summary>
  /// Display the user list
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel());
  }

  /// <summary>
  /// Display the user list
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> List(ViewModels.UserIndex viewModel)
  {
    return View("_UserList", await BuildViewModel(viewModel));
  }

  /// <summary>
  /// Reset filter options
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> ResetFilter(ViewModels.UserIndex viewModel)
  {
    viewModel.FilterSelections = new();
    ModelState.Clear();
    return View("_FilterSettings", await BuildViewModel(viewModel));
  }

  /// <summary>
  /// Export all users to excel.
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Export()
  {
    IList<User> users = await this.UserManager.List(this.Context.Site);

    ExcelWriter<User> exporter = new 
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

    return File(exporter.GetOutputStream(), ExcelWriter.MIMETYPE_EXCEL, $"Users Export {DateTime.UtcNow}.xlsx");
  }

  /// <summary>
  /// Display the user editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Editor(Guid id)
  {
    ViewModels.UserEditor viewModel;

    viewModel = await BuildViewModel(id == Guid.Empty ? await this.UserManager.CreateNew(this.Context.Site) : await this.UserManager.Get(this.Context.Site, id));

    if (viewModel.User.Profile.Where(propertyValue => propertyValue.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List).Any())
    {
      // Populate all user property lists.
      foreach (var item in viewModel.User.Profile.Where(value => value.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List))
      {
        if (item.UserProfileProperty.ValuesListId != null)
        {
          var list = await this.ListManager.Get(item.UserProfileProperty.ValuesListId.Value);
          if (list != null)
          {
            viewModel.ValuesList.TryAdd(item.UserProfileProperty.Id, list);
          }
        }
      }
    }


    return View("Editor", viewModel);
  }

  [HttpGet]
  public async Task<ActionResult> AddUser()
  {
    User newUser = await this.UserManager.CreateNew(this.Context.Site);
    newUser.Verified = true;
    newUser.Approved = true;

    return View("Editor", await BuildViewModel(newUser));
  }

  [HttpPost]
  public async Task<ActionResult> AddRole(ViewModels.UserEditor viewModel)
  {
    await this.UserManager.AddRole(viewModel.User, viewModel.SelectedRoleId);
    //this.UserManager.SetupUserProfileProperties(viewModel.User);
    return View("Editor", await BuildViewModel(viewModel.User));
  }

  [HttpPost]
  public async Task<ActionResult> DisableUserMfa(ViewModels.UserEditor viewModel)
  {
    User user = await this.UserManager.Get(viewModel.User.Id);

    if (user == null)
    {
      return BadRequest();
    }

    foreach(UserMfaProviderConfiguration config in user.MfaProviderConfigurations)
    {
      await this.UserManager.DeleteUserMfaConfiguration(user, config);
    }
    
    return View("Editor", await BuildViewModel(viewModel.User));
  }

  [HttpPost]
  public async Task<ActionResult> Save(ViewModels.UserEditor viewModel)
  {
    this.ControllerContext.ModelState.Remove($"{nameof(ViewModels.UserEditor.User)}.{nameof(ViewModels.UserEditor.User.UserName)}");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.UserEditor.User)}.{nameof(ViewModels.UserEditor.User.Profile)}");

    // repopulate user profile properties from the database.
    foreach (UserProfileValue profileValue in viewModel.User.Profile)
    {
      profileValue.UserProfileProperty = await this.SiteManager.GetUserProfileProperty(profileValue.UserProfileProperty.Id);
    }

    // only save a password for a new user (and if they entered one)
    if (viewModel.User.Id == Guid.Empty)
    {
      if (viewModel.User.Secrets == null)
      {
        viewModel.User.Secrets = new();
      }

      if (!String.IsNullOrEmpty(viewModel.EnteredPassword))
      {
        Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState = await this.UserManager.ValidatePasswordComplexity(nameof(viewModel.EnteredPassword), viewModel.EnteredPassword);
        if (!modelState.IsValid)
        {
          foreach (System.Collections.Generic.KeyValuePair<string, ModelStateEntry> error in modelState)
          {
            this.ControllerContext.ModelState.AddModelError(error.Key, error.Value.Errors.FirstOrDefault()?.ErrorMessage ?? "An unspecified error occurred.");
          }
        }

        viewModel.User.Secrets.SetPassword(viewModel.EnteredPassword);
        if (this.PasswordOptions.PasswordExpiry.HasValue)
        {
          viewModel.User.Secrets.PasswordExpiryDate = DateTime.UtcNow.Add(this.PasswordOptions.PasswordExpiry.Value);
        }
      }
      else
      {
        return BadRequest("Please enter a password.");
      }
    }
    else
    {
      // We must re-read viewModel.User.Secrets for existing users because model binding always creates a new (empty) .Secrets object, which would cause
      // the data provider to overwrite an existing user's secrets record with blanks.  

      viewModel.User.Secrets = (await this.UserManager.Get(viewModel.User.Id)).Secrets;
    }

    Validate(viewModel);

    // Only display the modelstate errors after validating the fields and user password complexity.
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    // If the user has no roles assigned (or they have all been deleted), model binding will set .Roles to null - which is interpreted
    // in the data provider as meaning "don't save role assignments".  We need to set roles to an empty list so that role assignments are
    // saved (that is, existing roles are removed).
    if (viewModel.User.Roles == null)
    {
      viewModel.User.Roles = new();
    }

    // If the user being edited is the currently logged in user, the approved and verified fields won't be shown, so we need
    // to get them  from the existing record
    if (viewModel.User.Id == ControllerContext.HttpContext.User.GetUserId())
    {
      User existing = await this.UserManager.Get(this.Context.Site, viewModel.User.Id);
      if (existing != null)
      {
        viewModel.User.Verified = existing.Verified;
        viewModel.User.Approved = existing.Approved;
      }
    }

    if (viewModel.User.Secrets != null && viewModel.ExpirePassword)
    {
      viewModel.User.Secrets.PasswordExpiryDate = DateTime.UtcNow;
    }

    await this.UserManager.Save(this.Context.Site, viewModel.User);

    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> UnlockUser(ViewModels.UserEditor viewModel)
  {
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    // only save a password for a new user (and if they entered one)
    if (viewModel.User.Id == Guid.Empty)
    {
      return BadRequest();
    }
    else
    {
      User user = await this.UserManager.Get(this.Context.Site, viewModel.User.Id);
      if (user == null)
      {
        return BadRequest();
      }
      else
      {
        // We must re-read viewModel.User.Secrets for existing users because model binding always creates a new (empty) .Secrets object, which would cause
        // the data provider to overwrite an existing user's secrets record with blanks.  
        await this.UserManager.UnlockUser(user);
      }
      return View("Editor", await BuildViewModel(user));
    }
  }

  [HttpPost]
  public async Task<ActionResult> SendVerification(ViewModels.UserEditor viewModel)
  {
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    // only save a password for a new user (and if they entered one)
    if (viewModel.User.Id == Guid.Empty)
    {
      return BadRequest();
    }
    else
    {
      User user = await this.UserManager.Get(this.Context.Site, viewModel.User.Id);
      if (user == null)
      {
        return BadRequest();
      }
      else
      {
        UserProfileValue email = user.Profile.GetProperty(ClaimTypes.Email);

        if (!String.IsNullOrEmpty(email?.Value))
        {
          SiteTemplateSelections templateSelections = this.Context.Site.GetSiteTemplateSelections();

          if (templateSelections.WelcomeNewUserTemplateId.HasValue)
          {
            MailTemplate template = await this.MailTemplateManager.Get(templateSelections.WelcomeNewUserTemplateId.Value);
            if (template != null)
            {
              await this.UserManager.SetVerificationToken(user);

              SitePages sitePages = this.Context.Site.GetSitePages();

              Abstractions.Models.Mail.Template.UserMailTemplateData args = new()
              {
                Site = this.Context.Site,
                User = user.GetCensored(),
                Url = new System.Uri(await GetLoginPageUri(), $"?token={user.Secrets.VerificationToken}").ToString(),
                LoginPage = sitePages.LoginPageId.HasValue ? await this.PageManager.Get(sitePages.LoginPageId.Value) : null,
                PrivacyPage = sitePages.PrivacyPageId.HasValue ? await this.PageManager.Get(sitePages.PrivacyPageId.Value) : null,
                TermsPage = sitePages.TermsPageId.HasValue ? await this.PageManager.Get(sitePages.TermsPageId.Value) : null
              };

              Logger.LogTrace("Sending 'Welcome new user' email {templateName} to user {userId}.", template.Name, user.Id);

              using (IMailClient mailClient = this.MailClientFactory.Create(this.Context.Site))
              {
                await mailClient.Send(template, args, email.Value);
                return Json(new { Title = "User Verification", Message = "User verification ('Welcome new user') email sent.", Icon = "alert" });
              }
            }
          }
          else
          {
            Logger.LogTrace("Not sending verification ('Welcome new user') to user {userId} because no 'Welcome new user' template is configured for site {siteId}.", user.Id, this.Context.Site.Id);
            return Json(new { Title = "User Verification", Message = "Your site does not have a 'Welcome new user' email template configured, no email was sent.", Icon = "error" });
          }
        }

        else
        {
          return BadRequest();
        }
      }
    }

    return Ok();
  }

  [HttpPost]
  public async Task<ActionResult> SendPasswordReset(ViewModels.UserEditor viewModel)
  {
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    // only save a password for a new user (and if they entered one)
    if (viewModel.User.Id == Guid.Empty)
    {
      return BadRequest();
    }
    else
    {
      User user = await this.UserManager.Get(this.Context.Site, viewModel.User.Id);
      if (user == null)
      {
        return BadRequest();
      }
      else
      {
        UserProfileValue email = user.Profile.GetProperty(ClaimTypes.Email);

        if (!String.IsNullOrEmpty(email?.Value))
        {
          SiteTemplateSelections templateSelections = this.Context.Site.GetSiteTemplateSelections();

          if (templateSelections.PasswordResetTemplateId.HasValue)
          {
            MailTemplate template = await this.MailTemplateManager.Get(templateSelections.PasswordResetTemplateId.Value);
            if (template != null)
            {
              await this.UserManager.SetPasswordResetToken(user);

              SitePages sitePages = this.Context.Site.GetSitePages();

              Abstractions.Models.Mail.Template.UserMailTemplateData args = new()
              {
                Site = this.Context.Site,
                User = user.GetCensored(),
                Url = new System.Uri(await GetLoginPageUri(), $"?token={user.Secrets.PasswordResetToken}").ToString(),
                LoginPage = sitePages.LoginPageId.HasValue ? await this.PageManager.Get(sitePages.LoginPageId.Value) : null,
                PrivacyPage = sitePages.PrivacyPageId.HasValue ? await this.PageManager.Get(sitePages.PrivacyPageId.Value) : null,
                TermsPage = sitePages.TermsPageId.HasValue ? await this.PageManager.Get(sitePages.TermsPageId.Value) : null
              };

              Logger.LogTrace("Sending password reset email {templateName} to user {userId}.", template.Name, user.Id);

              using (IMailClient mailClient = this.MailClientFactory.Create(this.Context.Site))
              {
                await mailClient.Send(template, args, email.Value);
                return Json(new { Title = "Password Reset", Message = "Password Reset email sent.", Icon = "alert" });
              }
            }
          }
          else
          {
            Logger.LogTrace("Not sending password reset to user {userId} because no password reset template is configured for site {siteId}.", user.Id, this.Context.Site.Id);
            return Json(new { Title = "Password Reset", Message = "Your site administrator has not configured a password reset email template.  Please contact the site administrator for help.", Icon = "error" });
          }
        }

        else
        {
          return BadRequest();
        }
      }
    }

    return Ok();
  }

  [HttpPost]
  public async Task<ActionResult> RemoveUserRole(ViewModels.UserEditor viewModel, Guid roleId)
  {
    await this.UserManager.RemoveRole(viewModel.User, roleId);
    //this.ControllerContext.ModelState.RemovePrefix("User.Roles");
    this.ControllerContext.ModelState.RemovePrefix($"{nameof(ViewModels.UserEditor.User)}.{nameof(ViewModels.UserEditor.User.Roles)}");
    return View("Editor", await BuildViewModel(viewModel.User));
  }

  [HttpPost]
  public async Task<ActionResult> DeleteUser(ViewModels.UserEditor viewModel)
  {
    await this.UserManager.Delete(viewModel.User);
    return View("Index", await BuildViewModel());
  }

  private async Task<IEnumerable<SelectListItem>> GetAvailableUserRoles(User user)
  {
    IEnumerable<Role> availableRoles = (await this.RoleManager.List(this.Context.Site))
      .Where
      (
        role => !role.Type.HasFlag(Role.RoleType.Restricted) && !user.Roles?.Contains(role) == true
      )
      .OrderBy(role => SiteRolesSortOrder(role))
      .ThenBy(role => role.Name);

    IEnumerable<string> roleGroups = availableRoles
      .Where(role => role.RoleGroup != null)
      .Select(role => role.RoleGroup.Name)
      .Distinct()
      .OrderBy(name => name);

    Dictionary<string, SelectListGroup> groups = roleGroups.ToDictionary(name => name, name => new SelectListGroup() { Name = name });

    return availableRoles.Select(role => new SelectListItem(role.Name + (role.Type.HasFlag(Role.RoleType.Disabled) ? " - [this Role has been disabled]" : ""), role.Id.ToString())
    {
      Group = groups.Where(group => role.RoleGroup != null && role.RoleGroup.Name == group.Key).FirstOrDefault().Value
    })
    .OrderBy(selectListItem => selectListItem.Group?.Name);
  }


  private async Task<IEnumerable<SelectListItem>> GetFilterRoles()
  {
    IEnumerable<Role> availableRoles = (await this.RoleManager.List(this.Context.Site))
      .Where
      (
        role => !role.Type.HasFlag(Role.RoleType.Restricted)
      )
      .OrderBy(role => role.Name);

    IEnumerable<string> roleGroups = availableRoles
      .Where(role => role.RoleGroup != null)
      .Select(role => role.RoleGroup.Name)
      .Distinct()
      .OrderBy(name => name);

    Dictionary<string, SelectListGroup> groups = roleGroups.ToDictionary(name => name, name => new SelectListGroup() { Name = name });

    return availableRoles.Select(role => new SelectListItem(role.Name, role.Id.ToString())
    {
      Group = groups.Where(group => role.RoleGroup != null && role.RoleGroup.Name == group.Key).FirstOrDefault().Value
    })
    .OrderBy(selectListItem => selectListItem.Group?.Name);
  }

  private System.Linq.Expressions.Expression<Func<User, bool>> BuildFilter(ViewModels.UserFilterOptions filterOptions)
  {
    return
    (
      user =>
      (
        filterOptions.RoleId == null || (user.Roles.Where(role => role.Id == filterOptions.RoleId).Any())
      )
      &&
      (
        filterOptions.Approved == ViewModels.UserFilterOptions.ApprovedFilter.All ||
        (filterOptions.Approved == ViewModels.UserFilterOptions.ApprovedFilter.ApprovedOnly && user.Approved) ||
        (filterOptions.Approved == ViewModels.UserFilterOptions.ApprovedFilter.NotApprovedOnly && !user.Approved)
      )
      &&
      (
        filterOptions.Verified == ViewModels.UserFilterOptions.VerifiedFilter.All ||
        (filterOptions.Verified == ViewModels.UserFilterOptions.VerifiedFilter.VerifiedOnly && user.Verified) ||
        (filterOptions.Verified == ViewModels.UserFilterOptions.VerifiedFilter.NotVerifiedOnly && !user.Verified)
      )
      &&
      (
        (filterOptions.SignupStartDate == null ||
          user.DateAdded >= filterOptions.SignupStartDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset)) &&
        (filterOptions.SignupEndDate == null ||
          user.DateAdded <= filterOptions.SignupEndDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset))
      )
      &&
      (
        (filterOptions.LastLoginStartDate == null ||
          user.Secrets.LastLoginDate >= filterOptions.LastLoginStartDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset)) &&
        (filterOptions.LastLoginEndDate == null ||
          user.Secrets.LastLoginDate <= filterOptions.LastLoginEndDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset))
      )
      &&
      (
        (filterOptions.ApprovedStartDate == null ||
          user.Secrets.ApprovedDate >= filterOptions.ApprovedStartDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset)) &&
        (filterOptions.ApprovedEndDate == null ||
          user.Secrets.ApprovedDate <= filterOptions.ApprovedEndDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset))
      )
      &&
      (
        (filterOptions.VerifiedStartDate == null ||
          user.Secrets.VerifiedDate >= filterOptions.VerifiedStartDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset)) &&
        (filterOptions.VerifiedEndDate == null ||
          user.Secrets.VerifiedDate <= filterOptions.VerifiedEndDate.Value.Add(Request.GetUserTimeZone().BaseUtcOffset))
      )
    );
  }

  private async Task<ViewModels.UserIndex> BuildViewModel()
  {
    return await BuildViewModel(new ViewModels.UserIndex());
  }

  private async Task<ViewModels.UserIndex> BuildViewModel(ViewModels.UserIndex viewModel)
  {
    if (String.IsNullOrEmpty(viewModel.SearchTerm))
    {
      viewModel.Users = await this.UserManager.List(this.Context.Site, viewModel.Users, BuildFilter(viewModel.FilterSelections));
    }
    else
    {
      viewModel.Users = await this.UserManager.Search(this.Context.Site, viewModel.SearchTerm, viewModel.Users, BuildFilter(viewModel.FilterSelections));
    }

    viewModel.Site = this.Context.Site;
    viewModel.FilterRoles = await GetFilterRoles();
    return viewModel;
  }

  private async Task<ViewModels.UserEditor> BuildViewModel(User user)
  {
    ViewModels.UserEditor viewModel = new();

    viewModel.User = user;

    viewModel.IsCurrentUser = (user.Id == ControllerContext.HttpContext.User.GetUserId());
    viewModel.IsPasswordExpired = user.Secrets?.PasswordExpiryDate < DateTime.UtcNow;
    viewModel.IsMfaEnabledForSite = this.Context.Site.MultifactorAuthenticationPolicy != Site.MultifactorAuthenticationPolicyOptions.Disabled;

    if (viewModel.User != null)
    {
      viewModel.AvailableRoles = await GetAvailableUserRoles(viewModel.User);

      // we must re-read secrets because this function is called with a user object that has been deserialized by MVC and will not 
      // contain secrets
      viewModel.User.Secrets = (await this.UserManager.Get(viewModel.User.Id))?.Secrets;
      if (viewModel.User.Secrets != null && viewModel.User.Secrets.IsLockedOut && viewModel.User.Secrets.LastLockoutDate.HasValue)
      {
        viewModel.LockoutResetDate = viewModel.User.Secrets.LastLockoutDate.Value.Add(this.PasswordOptions.FailedPasswordLockoutReset);
      }

      // we need to re-read MFA configs as well
      viewModel.User.MfaProviderConfigurations = await this.UserManager.ListUserMfaConfigurations(viewModel.User);
    }

    return viewModel;
  }

  private async Task<System.Uri> GetLoginPageUri()
  {
    PageRoute loginPageRoute;
    Page loginPage = await this.PageManager.Get(this.Context.Site.GetSitePages().LoginPageId.Value);
    if (loginPage != null)
    {
      loginPageRoute = loginPage.DefaultPageRoute();
      return Url.GetAbsoluteUri(loginPageRoute.Path);
    }
    else
    {
      //RouteValueDictionary routeDictionary = new();

      //routeDictionary.Add("area", "User");
      //routeDictionary.Add("controller", "Account");
      //routeDictionary.Add("action", "Index");
      //return Url.GetAbsoluteUri(this.LinkGenerator.GetPathByRouteValues("Admin", routeDictionary, this.ControllerContext.HttpContext.Request.PathBase, FragmentString.Empty, null));

      return Url.GetAbsoluteUri(this.Url.AreaAction("Index", "Account", "User"));

    }
  }

  private void Validate(ViewModels.UserEditor viewModel)
  {
    foreach (var item in viewModel.User.Profile.Select((value, index) => new { Property = value, Index = index }))
    {
      if (item.Property.UserProfileProperty.IsRequired && string.IsNullOrEmpty(item.Property.Value))
      {
        if (item.Property.UserProfileProperty.DataType == UserProfileProperty.DataTypes.List)
        {
          // If the property is a list, is required and is not a valid list, user can't select a value.
        }
        else
        {
          ControllerContext.ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} is required.");
        }
      }
      else
      {
        switch (item.Property.UserProfileProperty.DataType)
        {
          case UserProfileProperty.DataTypes.Text:
          case UserProfileProperty.DataTypes.Multiline:
            break;

          case UserProfileProperty.DataTypes.Date:
            // Invalid date/datetime inputs should be filtered by the browser and should not hit these errors at all.
            // https://html.spec.whatwg.org/multipage/input.html#date-state-(type=date)
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateOnly.TryParse(item.Property.Value, out _))
            {
              ControllerContext.ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} must be a date.");
            }
            break;

          case UserProfileProperty.DataTypes.Datetime:
            if (!string.IsNullOrEmpty(item.Property.Value) && !DateTime.TryParse(item.Property.Value, out _))
            {
              ControllerContext.ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} must be a datetime.");
            }
            break;

          case UserProfileProperty.DataTypes.List:
            break;

          case UserProfileProperty.DataTypes.Checkbox:
            break;

          case UserProfileProperty.DataTypes.Integer:
            if (item.Property.UserProfileProperty.IsRequired && !int.TryParse(item.Property.Value, out _))
            {
              ControllerContext.ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} must be an integer.");
            }
            break;
        }

        if (!string.IsNullOrEmpty(item.Property.Value))
        {
          if (item.Property.UserProfileProperty.MaxLength > 0 && item.Property.Value.Length > item.Property.UserProfileProperty.MaxLength)
          {
            ControllerContext.ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index].Value, $"{item.Property.UserProfileProperty.Name} no more than {item.Property.UserProfileProperty.MaxLength} characters.");
          }

          if (!string.IsNullOrEmpty(item.Property.UserProfileProperty.ValidationExpression))
          {
            try
            {
              // Wrap the validation expression with ^(?: and )$ to ensure it matches the entire string. This is to make 
              // it consistent with the HTML input element pattern attribute.
              string expression = $"^(?:{item.Property.UserProfileProperty.ValidationExpression})$";
              if (!System.Text.RegularExpressions.Regex.IsMatch(item.Property.Value, expression))
              {
                ModelState.AddModelError<ViewModels.UserEditor>(model => model.User.Profile[item.Index], $"The format of {item.Property.UserProfileProperty.Name} is not valid.");
              }
            }
            catch (Exception ex)
            {
              Logger.LogError(ex, "The validation regular expression for '{property}' is invalid.", item.Property.UserProfileProperty.Name);
            }
          }
        }
      }
    }
  }

  private int SiteRolesSortOrder(Role role)
  {
    if (this.Context.Site.AllUsersRole?.Equals(role) == true)
    {
      return 1;
    }

    if (this.Context.Site.AnonymousUsersRole?.Equals(role) == true)
    {
      return 2;
    }

    if (this.Context.Site.RegisteredUsersRole?.Equals(role) == true)
    {
      return 3;
    }

    if (this.Context.Site.AdministratorsRole?.Equals(role) == true)
    {
      return 4;
    }

    if (role.Name == "-")
    {
      return 5;
    }

    return 1000;
  }
}

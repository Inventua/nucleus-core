using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;

namespace Nucleus.Web.Admin.ViewModels;

public class SiteEditor
{
  public Boolean IsCurrentSiteEditor { get; set; }

  public Boolean IsCurrentSite { get; set; }
  public Site Site { get; set; }
    
  public string SelectedTemplate { get; set; }

  public Boolean EditHomeDirectory { get; set; }

  /// These properties are used to set the Site.
  public Boolean AllowPublicRegistration { get; set; }
  public Boolean RequireEmailVerification { get; set; }
  public Boolean RequireApproval { get; set; }


  public IEnumerable<LayoutDefinition> Layouts { get; set; }
  public IEnumerable<ContainerDefinition> Containers { get; set; }
  public IEnumerable<Role> Roles { get; set; }
  public IEnumerable<MailTemplate> MailTemplates { get; set; }
  public SiteAlias Alias { get; set; }
  public UserProfileProperty Property { get; set; }

  public List<SiteGroup> SiteGroups { get; set; }

  public SiteTemplateSelections SiteTemplateSelections { get; set; }


  public PageMenu PageMenu { get; set; }

  /// <summary>
  /// List of pages for the site, used by the page editor and other administrative interfaces.
  /// </summary>
  public IEnumerable<Page> Pages { get; set; }

  // favicon
  public Nucleus.Abstractions.Models.FileSystem.File SelectedIconFile { get; set; }
  public Nucleus.Abstractions.Models.FileSystem.File SelectedLogoFile { get; set; }
  public Nucleus.Abstractions.Models.FileSystem.File SelectedCssFile { get; set; }

  /// <summary>
  /// CSS content for the site, used by the CSS editor.
  /// </summary>
  public string CssContent { get; set; }

  public IEnumerable<List> DataTypeValueLists { get; set; }

  /// <summary>
  /// List of user profile property categories.
  /// </summary>
  public IEnumerable<string> UserProfilePropertyCategories { get; set; } = [];

 

  /// <summary>
  /// If set, represents the Id of the login page.
  /// </summary>
  public Guid? LoginPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the user registration page.
  /// </summary>
  public Guid? UserRegisterPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the user profile page.
  /// </summary>
  public Guid? UserProfilePageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the user change password page.
  /// </summary>
  public Guid? UserChangePasswordPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the terms page.
  /// </summary>
  public Guid? TermsPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the privacy page.
  /// </summary>
  public Guid? PrivacyPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the error page.
  /// </summary>
  public Guid? ErrorPageId { get; set; }

  /// <summary>
  /// If set, represents the Id of the 404-not found page.
  /// </summary>
  public Guid? NotFoundPageId { get; set; }


}

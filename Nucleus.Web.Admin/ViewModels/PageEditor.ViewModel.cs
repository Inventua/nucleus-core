using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Permissions;

namespace Nucleus.Web.Admin.ViewModels;

public class PageEditor
{
  public enum PageEditorModes
  {
    Default,
    Single,
    Standalone
  }

  public Site Site { get; set; }

  public string UseLayout { get; set; }

  public PageEditorModes PageEditorMode { get; set; } = PageEditorModes.Default;

  public Boolean CanDeletePage { get; set; }

  public Page Page { get; set; } = new Page();

  public PageMenu ParentPageMenu { get; set; }

  public PageMenu LinkPageMenu { get; set; }

  public IEnumerable<LayoutDefinition> Layouts { get; set; }

  public IEnumerable<ContainerDefinition> PageContainers { get; set; }

  public Guid SelectedPageRoleId { get; set; }

  public IEnumerable<SelectListItem> AvailablePageRoles { get; set; }

  public IEnumerable<String> PagePanes { get; set; }

  public List<PermissionType> PagePermissionTypes { get; set; }

  public PermissionsList PagePermissions { get; set; } = new();

  public Boolean DisableCopyPagePermissions { get; set; }

  public Nucleus.Abstractions.Models.FileSystem.File SelectedLinkFile { get; set; }

  public Nucleus.Abstractions.Models.FileSystem.File SelectedCssFile { get; set; }

  /// <summary>
  /// CSS content for the site, used by the CSS editor.
  /// </summary>
  public string CssContent { get; set; }
}

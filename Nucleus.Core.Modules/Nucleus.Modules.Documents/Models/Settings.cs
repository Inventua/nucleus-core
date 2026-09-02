using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using System;

namespace Nucleus.Modules.Documents.Models;

public class Settings
{
  private class ModuleSettingsKeys
  {
    public const string MODULESETTING_CATEGORYLIST_ID = "documents:categorylistid";
    public const string MODULESETTING_DEFAULTFOLDER_ID = "documents:defaultfolder:provider-id";
    public const string MODULESETTING_ALLOWSORTING = "documents:allowsorting";
    public const string MODULESETTING_LAYOUT = "documents:layout";

    public const string MODULESETTING_SHOW_CATEGORY = "documents:show:category";
    public const string MODULESETTING_SHOW_SIZE = "documents:show:size";
    public const string MODULESETTING_SHOW_MODIFIEDDATE = "documents:show:modifieddate";
    public const string MODULESETTING_SHOW_DESCRIPTION = "documents:show:description";
    public const string MODULESETTING_DEFAULTSORTORDER = "documents:defaultsortorder";
    public const string MODULESETTING_DEFAULTSORTDESCENDING = "documents:defaultsortdescending";
  }

  public Guid CategoryListId { get; set; } = Guid.Empty;
  public Boolean AllowSorting { get; set; }
  public Guid SelectedFolderId { get; set; } = Guid.Empty;
  public string Layout { get; set; } = "Table";

  public Boolean ShowCategory { get; set; }
  public Boolean ShowSize { get; set; }
  public Boolean ShowDescription { get; set; }
  public Boolean ShowModifiedDate { get; set; }

  public string DefaultSortOrder { get; set; }
  public Boolean DefaultSortDescending { get; set; }

  public void GetSettings(PageModule module)
  {
    this.CategoryListId = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_CATEGORYLIST_ID, this.CategoryListId);
    this.SelectedFolderId = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_DEFAULTFOLDER_ID, this.SelectedFolderId);
    this.AllowSorting = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_ALLOWSORTING, this.AllowSorting);
    this.Layout = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_LAYOUT, this.Layout);

    this.ShowCategory = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_SHOW_CATEGORY, this.ShowCategory);
    this.ShowDescription = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_SHOW_DESCRIPTION, this.ShowDescription);
    this.ShowModifiedDate = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_SHOW_MODIFIEDDATE, this.ShowModifiedDate);
    this.ShowSize = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_SHOW_SIZE, this.ShowSize);
    this.DefaultSortOrder = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_DEFAULTSORTORDER, this.DefaultSortOrder);
    this.DefaultSortDescending = module.ModuleSettings.Get(ModuleSettingsKeys.MODULESETTING_DEFAULTSORTDESCENDING, this.DefaultSortDescending);
  }

  public void SetSettings(PageModule module)
  {
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_CATEGORYLIST_ID, this.CategoryListId);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_DEFAULTFOLDER_ID, this.SelectedFolderId);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_ALLOWSORTING, this.AllowSorting);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_LAYOUT, this.Layout);

    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_SHOW_CATEGORY, this.ShowCategory);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_SHOW_DESCRIPTION, this.ShowDescription);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_SHOW_MODIFIEDDATE, this.ShowModifiedDate);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_SHOW_SIZE, this.ShowSize);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_DEFAULTSORTORDER, this.DefaultSortOrder);
    module.ModuleSettings.Set(ModuleSettingsKeys.MODULESETTING_DEFAULTSORTDESCENDING, this.DefaultSortDescending);
  }

}

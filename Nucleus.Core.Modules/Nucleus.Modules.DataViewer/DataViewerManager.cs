using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Data.Common;
using Nucleus.Modules.DataViewer.DataProviders;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer;

public class DataViewerManager
{

  private IDataProviderFactory DataProviderFactory { get; }
  private ICacheManager CacheManager { get; }


  /// <summary>
  /// Path to the Documents Viewer Layouts folder.
  /// </summary>
  /// <remarks>
  /// New Viewer Layouts can be added in this folder by this or other extensions.
  /// </remarks>
  internal const string DOCUMENT_VIEWER_PATH = "Extensions/DataViewer/Views/";


  public DataViewerManager(IDataProviderFactory dataProviderFactory, ICacheManager cacheManager)
  {
    this.CacheManager = cacheManager;
    this.DataProviderFactory = dataProviderFactory;
  }

  public async Task SaveColumns(PageModule module, List<Column> columns)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      foreach (Column column in columns.Where(col => col.IsDeleted))
      {
        await dataProvider.DeleteColumn(module, column);
      }
      foreach (Column column in columns.Where(col => !col.IsDeleted))
      {
        await dataProvider.SaveColumn(module, column);
      }
    }
  }

  public async Task<List<Column>> ListColumns(PageModule module)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      List<Column> result = await dataProvider.ListColumns(module);

      foreach (var (index, column) in result.Index())
      {
        column.SortOrder = (index + 1) * 10;
      }

      return result;
    }
  }

  /// <summary>
  /// Copy saved settings for columns in <paramref name="savedColumns"/> to the columns list in <paramref name="detectedColumns"/>.
  /// </summary>
  /// <param name="savedColumns"></param>
  /// <param name="detectedColumns"></param>
  /// <param name="keepMissingColumns">Specifies whether to keep columns from savedColumns that are not present in detectedColumns. This option is used when refreshing the columns list in the settings UI.</param>
  /// <returns></returns>
  /// <remarks>
  /// Any columns in <paramref name="savedColumns"/> that do not have a matching key in <paramref name="detectedColumns"/> will not 
  /// be returned. 
  /// - Detected columns are treated as the authoritative source because they are derived from the returned data. 
  /// - We must maintain the original sort order of the detected columns, so that the values in <see cref="Models.Results.Results"/> match 
  ///   the order of the columns. 
  /// - The ordinal order of the returned columns list is not the rendering order - we use the SortOrder property in 
  ///   Razor views to determine that. It is the order that the values are returned in.
  /// </remarks>
  public List<Models.Column> MergeColumns(List<Models.Column> savedColumns, List<Models.Column> detectedColumns, bool keepMissingColumns)
  {
    if (detectedColumns == null)
    {
      return savedColumns;
    }

    if (savedColumns != null)
    {
      foreach (Models.Column savedColumn in savedColumns)
      {
        Models.Column existingColumn = detectedColumns
          .Where(existing => existing.Key == savedColumn.Key)
          .FirstOrDefault();

        if (existingColumn != null)
        {
          // copy column settings
          existingColumn.IsVisible = savedColumn.IsVisible;
          existingColumn.Heading = savedColumn.Heading;
          existingColumn.Format = savedColumn.Format;
          existingColumn.CssClass = savedColumn.CssClass;
          existingColumn.Alignment = savedColumn.Alignment;
          existingColumn.SortOrder = savedColumn.SortOrder;
        }
        else if (keepMissingColumns)
        {
          detectedColumns.Add(savedColumn);
        }
      }
    }

    detectedColumns?.ForEach(Column =>
    {
      // ensure all columns have an initial sort order
      if (Column.SortOrder == 0)
      {
        Column.SortOrder = (detectedColumns.IndexOf(Column) + 1) * 10;
      }
    });

    return detectedColumns;
  }

  public async Task SaveParameters(PageModule module, List<Parameter> parameters)
  {    
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      foreach (Parameter parameter in parameters.Where(parm => parm.IsDeleted))
      {
        await dataProvider.DeleteParameter(module, parameter);
      }
      foreach (Parameter parameter in parameters.Where(parm => !parm.IsDeleted))
      {
        await dataProvider.SaveParameter(module, parameter);
      }
    }
  }

  public async Task<List<Parameter>> ListParameters(PageModule module)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      List<Parameter> result = await dataProvider.ListParameters(module);

      return result;
    }
  }

  public async Task DeleteParameter(PageModule module, Parameter parameter)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      await dataProvider.DeleteParameter(module, parameter);
    }
  }


  public async Task SaveHeaders(PageModule module, List<Header> headers)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      foreach (Header header in headers.Where(parm => parm.IsDeleted))
      {
        await dataProvider.DeleteHeader(module, header);
      }
      foreach (Header header in headers.Where(parm => !parm.IsDeleted))
      {
        await dataProvider.SaveHeader(module, header);
      }
    }
  }

  public async Task<List<Header>> ListHeaders(PageModule module)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      List<Header> result = await dataProvider.ListHeaders(module);

      return result;
    }
  }

  public async Task DeleteHeader(PageModule module, Header header)
  {
    using (IDataViewerDataProvider dataProvider = this.DataProviderFactory.CreateProvider<IDataViewerDataProvider>())
    {
      await dataProvider.DeleteHeader(module, header);
    }
  }
}

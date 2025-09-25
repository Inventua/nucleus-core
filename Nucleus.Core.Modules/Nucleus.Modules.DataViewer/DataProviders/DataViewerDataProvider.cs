using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Abstractions.Models;
using Nucleus.Modules.DataViewer.Models;

namespace Nucleus.Modules.DataViewer.DataProviders;

/// <summary>
/// DataViewer module data provider.
/// </summary>
public class DataViewerDataProvider : Nucleus.Data.EntityFramework.DataProvider, IDataViewerDataProvider
{
  protected IEventDispatcher EventManager { get; }
  protected new DataViewerDbContext Context { get; }

  public DataViewerDataProvider(DataViewerDbContext context, IEventDispatcher eventManager, ILogger<DataViewerDataProvider> logger) : base(context, logger)
  {
    this.EventManager = eventManager;
    this.Context = context;
  }

  /// <summary>
  /// Read a list of columns for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public async Task<List<Column>> ListColumns(PageModule pageModule)
  {
    return await this.Context.Columns
      .Where(column => EF.Property<Guid>(column, "ModuleId") == pageModule.Id)
      .AsNoTracking()
      .OrderBy(column => column.SortOrder)
      .ToListAsync();
  }

  /// <summary>
  /// Save (add or update) the specified column.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="column"></param>
  /// <returns></returns>
  public async Task SaveColumn(PageModule pageModule, Column column)
  {
    Action raiseEvent;

    Boolean isNew = !await this.Context.Columns
      .Where(existing => existing.Key == column.Key && existing.ModuleId == pageModule.Id)
      .AnyAsync();

    column.ModuleId = pageModule.Id;
    this.Context.Attach(column);

    if (isNew)
    {
      if (column.SortOrder == 0)
      {
        column.SortOrder = await GetColumnTopSortOrder(pageModule.Id) + 10;
      }
      this.Context.Entry(column).State = EntityState.Added;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Column, Create>(column); });
    }
    else
    {
      this.Context.Entry(column).State = EntityState.Modified;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Column, Update>(column); });
    }

    await this.Context.SaveChangesAsync<Column>();

    raiseEvent.Invoke();
  }

  /// <summary>
  /// Delete the specified column.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="column"></param>
  /// <returns></returns>
  public async Task DeleteColumn(PageModule pageModule, Column column)
  {
    Column existing = await this.Context.Columns
      .Where(existing => existing.ModuleId == pageModule.Id && existing.Key == column.Key)
      .FirstOrDefaultAsync();

    this.Context.Remove(existing);
    await this.Context.SaveChangesAsync<Column>();
  }

  /// <summary>
  /// Get the highest sort order value for columns in the specified module. Used to add new records to the end of the sort order.
  /// </summary>
  /// <param name="moduleId"></param>
  /// <returns></returns>
  private async Task<int> GetColumnTopSortOrder(Guid moduleId)
  {
    Column column = await this.Context.Columns
      .Where(column => column.ModuleId == moduleId)
      .OrderByDescending(column => column.SortOrder)
      .FirstOrDefaultAsync();

    return column == null ? 10 : column.SortOrder;
  }

  /// <summary>
  /// Read a list of parameters for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public async Task<List<Parameter>> ListParameters(PageModule pageModule)
  {
    return await this.Context.Parameters
      .Where(parameter => EF.Property<Guid>(parameter, "ModuleId") == pageModule.Id)
      .AsNoTracking()
      .ToListAsync();
  }

  /// <summary>
  /// Save (add or update) the specified parameter.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="parameter"></param>
  /// <returns></returns>
  public async Task SaveParameter(PageModule pageModule, Parameter parameter)
  {
    Action raiseEvent;

    Boolean isNew = !await this.Context.Parameters
      .Where(existing => existing.Key == parameter.Key && existing.ModuleId == pageModule.Id)
      .AnyAsync();

    parameter.ModuleId = pageModule.Id;
    this.Context.Attach(parameter);

    if (isNew)
    {
      this.Context.Entry(parameter).State = EntityState.Added;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Parameter, Create>(parameter); });
    }
    else
    {
      this.Context.Entry(parameter).State = EntityState.Modified;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Parameter, Update>(parameter); });
    }

    await this.Context.SaveChangesAsync<Parameter>();

    raiseEvent.Invoke();
  }

  /// <summary>
  /// Delete the specified parameter.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="parameter"></param>
  /// <returns></returns>

  public async Task DeleteParameter(PageModule pageModule, Parameter parameter)
  {
    Parameter existing = await this.Context.Parameters
      .Where(existing => existing.ModuleId == pageModule.Id && existing.Key == parameter.Key)
      .FirstOrDefaultAsync();

    this.Context.Remove(existing);
    await this.Context.SaveChangesAsync<Parameter>();
  }

  /// <summary>
  /// Read a list of Http headers for the specified module.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <returns></returns>
  public async Task<List<Header>> ListHeaders(PageModule pageModule)
  {
    return await this.Context.Headers
      .Where(header => EF.Property<Guid>(header, "ModuleId") == pageModule.Id)
      .AsNoTracking()
      .OrderBy(header => header.Name)
      .ToListAsync();
  }

  /// <summary>
  /// Save (add or update) the specified Http header.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="header"></param>
  /// <returns></returns>
  public async Task SaveHeader(PageModule pageModule, Header header)
  {
    Action raiseEvent;

    Boolean isNew = !await this.Context.Headers
      .Where(existing => existing.Name == header.Name && existing.ModuleId == pageModule.Id)
      .AnyAsync();

    header.ModuleId = pageModule.Id;
    this.Context.Attach(header);

    if (isNew)
    {      
      this.Context.Entry(header).State = EntityState.Added;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Header, Create>(header); });
    }
    else
    {
      this.Context.Entry(header).State = EntityState.Modified;
      raiseEvent = new(() => { this.EventManager.RaiseEvent<Header, Update>(header); });
    }

    await this.Context.SaveChangesAsync<Header>();

    raiseEvent.Invoke();
  }

  /// <summary>
  /// Delete the specified Http header.
  /// </summary>
  /// <param name="pageModule"></param>
  /// <param name="header"></param>
  /// <returns></returns>
  public async Task DeleteHeader(PageModule pageModule, Header header)
  {
    Header existing = await this.Context.Headers
      .Where(existing => existing.ModuleId == pageModule.Id && existing.Name == header.Name)
      .FirstOrDefaultAsync();

    this.Context.Remove(existing);
    await this.Context.SaveChangesAsync<Header>();
  }
}
using System;
using Nucleus.Abstractions.Models;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Modules.DataViewer.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Reflection;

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


  public async Task<List<Column>> ListColumns(PageModule pageModule)
  {
    return await this.Context.Columns
      .Where(column => EF.Property<Guid>(column, "ModuleId") == pageModule.Id)
      .AsNoTracking()
      .OrderBy(column => column.SortOrder)
      .ToListAsync();
  }

  public async Task SaveColumn(PageModule pageModule, Column column)
  {
    
      Action raiseEvent;

      Boolean isNew = ! await this.Context.Columns
        .Where(existing => existing.Key == column.Key && existing.ModuleId == pageModule.Id)
        .AnyAsync();

      column.ModuleId = pageModule.Id;
      this.Context.Attach(column);

      if (isNew)
      {
        column.SortOrder = await GetTopSortOrder(pageModule.Id) + 10;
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

  public async Task DeleteColumn(PageModule pageModule, Column column)
  {
    Column existing = await this.Context.Columns
      .Where(existing => existing.ModuleId == pageModule.Id && existing.Key == column.Key)
      .FirstOrDefaultAsync();

    this.Context.Remove(existing);
    await this.Context.SaveChangesAsync<Column>();
  }


  private async Task<int> GetTopSortOrder(Guid moduleId)
  {
    Column column = await this.Context.Columns
      .Where(column => column.ModuleId == moduleId)
      .OrderByDescending(column => column.SortOrder)
      .FirstOrDefaultAsync();

    return column == null ? 10 : column.SortOrder;
  }

  public async Task<List<Parameter>> ListParameters(PageModule pageModule)
  {
    return await this.Context.Parameters
      .Where(parameter => EF.Property<Guid>(parameter, "ModuleId") == pageModule.Id)
      .AsNoTracking()
      .ToListAsync();
  }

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

  public async Task DeleteParameter(PageModule pageModule, Parameter parameter)
  {
    Parameter existing = await this.Context.Parameters
      .Where(existing => existing.ModuleId == pageModule.Id && existing.Key == parameter.Key)
      .FirstOrDefaultAsync();

    this.Context.Remove(existing);
    await this.Context.SaveChangesAsync<Parameter>();
  }
}
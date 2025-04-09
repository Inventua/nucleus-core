using System;
using Nucleus.Abstractions.Models;
using Microsoft.Extensions.Logging;
using Nucleus.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using Nucleus.Abstractions.EventHandlers;
using Nucleus.Abstractions.EventHandlers.SystemEventTypes;
using Nucleus.Modules.Maps.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Nucleus.Modules.Maps.DataProviders
{
	/// <summary>
	/// Map Markers module data provider.
	/// </summary>
	/// <remarks>
	/// This class implements the IDocumentsDataProvider interface, and inherits the base Nucleus entity framework data provider class.
	/// </remarks>
	public class MapsDataProvider : Nucleus.Data.EntityFramework.DataProvider, IMapsDataProvider
	{
		protected IEventDispatcher EventManager { get; }
		protected new MapsDbContext Context { get; }

		public MapsDataProvider(MapsDbContext context, IEventDispatcher eventManager, ILogger<MapsDataProvider> logger) : base(context, logger)
		{
			this.EventManager = eventManager;
			this.Context = context;
		}

		//public async Task<MapMarker> Get(Guid id)
		//{
		//	return await this.Context.Documents
		//		.Where(document => document.Id == id)
		//		.Include(document => document.Category)
		//		.Include(document => document.File)
		//		.AsNoTracking()
		//		.FirstOrDefaultAsync();
		//}

		public async Task<List<MapMarker>> ListMarkers(PageModule pageModule)
		{
			return await this.Context.MapMarkers
				.Where(document => EF.Property<Guid>(document, "ModuleId") == pageModule.Id)
				//.Include(document => document.Category)
				//.Include(document => document.File)
				.AsNoTracking()
				.AsSingleQuery()
				//.OrderBy(document => document.SortOrder)
				.ToListAsync();
		}

		public async Task SaveMarker(PageModule pageModule, MapMarker mapMarker)
		{
			Action raiseEvent;

			Boolean isNew = !await this.Context.MapMarkers.Where(existing => existing.Id == mapMarker.Id).AnyAsync();

			this.Context.Attach(mapMarker);
			this.Context.Entry(mapMarker).Property("ModuleId").CurrentValue = pageModule.Id;

			if (isNew)
			{
				//document.SortOrder = await GetTopDocumentSortOrder(pageModule.Id) + 10;
				this.Context.Entry(mapMarker).State = EntityState.Added;
				raiseEvent = new(() => { this.EventManager.RaiseEvent<MapMarker, Create>(mapMarker); });
			}
			else
			{
				this.Context.Entry(mapMarker).State = EntityState.Modified;
				raiseEvent = new(() => { this.EventManager.RaiseEvent<MapMarker, Update>(mapMarker); });
			}

			await this.Context.SaveChangesAsync<MapMarker>();

			raiseEvent.Invoke();
		}

		public async Task DeleteMarker(MapMarker mapMarker)
		{
			this.Context.Remove(mapMarker);
			await this.Context.SaveChangesAsync<MapMarker>();
		}


    ////private async Task<int> GetTopDocumentSortOrder(Guid moduleId)
    ////{
    ////	MapMarker document = await this.Context.mapMarker
    ////      .Where(document => EF.Property<Guid>(document, "ModuleId") == moduleId)
    ////		//.OrderByDescending(document => document.SortOrder)
    ////		.FirstOrDefaultAsync();

    ////	return document == null ? 10 : document.SortOrder;
    ////}

	}
}
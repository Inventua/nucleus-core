using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;

namespace Nucleus.Modules.DataViewer.DataProviders;

public interface IDataViewerDataProvider : IDisposable
{
  public Task<List<Models.Column>> ListColumns(PageModule pageModule);
  public Task SaveColumn(PageModule pageModule, Models.Column column);
  public Task DeleteColumn(PageModule pageModule, Models.Column column);


  public Task<List<Models.Parameter>> ListParameters(PageModule pageModule);
  public Task SaveParameter(PageModule pageModule, Models.Parameter parameter);
  public Task DeleteParameter(PageModule pageModule, Models.Parameter parameter);
}

namespace Nucleus.Modules.DataViewer.DataSources;

/// <summary>
/// Marker interface for data source settings implementations. The InterfaceBinderProvider model binder which is set up 
/// in <see cref="Nucleus.Modules.DataViewer.Startup"/> uses this interface to bind the settings model for the selected Data Source type 
/// to <see cref="ViewModels.Settings.DataSourceSettings"/>.
/// </summary>
public interface IDataSourceSettings
{
}

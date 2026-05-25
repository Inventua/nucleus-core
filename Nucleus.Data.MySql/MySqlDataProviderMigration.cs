using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Nucleus.Data.EntityFramework;

namespace Nucleus.Data.MySql;

/// <summary>
/// MySql implementation of the data migration provider.
/// </summary>
/// <typeparam name="TDataProvider">
/// Type of the data provider implementation that this class handles migration for.
/// </typeparam>
/// <remarks>
/// Inherits the entity framework implementation and adds a database type so that script resources can be located.
/// </remarks>
public class MySqlDataProviderMigration<TDataProvider> : Nucleus.Data.EntityFramework.DataProviderMigration<TDataProvider>
	where TDataProvider : Nucleus.Data.Common.DataProvider
{
	/// <summary>
	/// Constructor
	/// </summary>
	/// <param name="provider"></param>
	/// <param name="eventDispatcher"></param>
	/// <param name="logger"></param>
	public MySqlDataProviderMigration(TDataProvider provider, Nucleus.Abstractions.EventHandlers.IEventDispatcher eventDispatcher, ILogger<DataProviderMigration<TDataProvider>> logger) : base((provider as Nucleus.Data.EntityFramework.DataProvider)?.Context, new string[] { "Migrations", "SqlServer" }, eventDispatcher, logger) { }

	/// <summary>
	/// Checks whether the specified database object exists.
	/// </summary>
	/// <param name="name"></param>
	/// <param name="type"></param>
	/// <returns></returns>
	override public Boolean DatabaseObjectExists(string name, DatabaseObjectTypes type)
	{
		int result;

		System.Data.Common.DbConnection connection = base.DbContext.Database.GetDbConnection();
		System.Data.Common.DbCommand command = connection.CreateCommand();

		switch (type)
		{
			case DatabaseObjectTypes.Table:
				command.CommandText = "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema=DATABASE() AND table_name=@objectName";
          CreateCommandParameter(command, "objectName", name);

          break;

			case DatabaseObjectTypes.Index:
				command.CommandText = "SELECT COUNT(*) FROM information_schema.statistics WHERE table_schema=DATABASE() AND index_name=@objectName";
          CreateCommandParameter(command, "objectName", name);

          break;

			case DatabaseObjectTypes.Column:
				string tableName = name.Substring(0, name.IndexOf('.'));
				string columnName = name.Substring(name.IndexOf('.') + 1);

          command.CommandText = "SELECT COUNT(*) FROM information_schema.columns WHERE table_schema=DATABASE() AND table_name=@objectName AND column_name=@columnName";
          CreateCommandParameter(command, "objectName", tableName); 
				CreateCommandParameter(command, "columnName", columnName);					
          break;

      default:
				return false;
		}				

		if (connection.State == System.Data.ConnectionState.Closed)
		{
			connection.Open();
		}

		// Enlist in the current transaction.  The underlying MySqlConnector library requires that all commands are run in the same transaction as the
		// currently-active transaction for the connection.  Reference: https://mysqlconnector.net/troubleshooting/transaction-usage/
		if (base.DbContext.Database.CurrentTransaction != null)
		{
			command.Transaction = base.DbContext.Database.CurrentTransaction.GetDbTransaction();
		}

		result = Convert.ToInt32(command.ExecuteScalar());

		return result > 0;
	}

	private void CreateCommandParameter(System.Data.Common.DbCommand command, string parameterName, string value)
	{
      System.Data.Common.DbParameter parameter = command.CreateParameter();
      parameter.ParameterName = parameterName;
      parameter.Value = value;
      command.Parameters.Add(parameter);
    }

}

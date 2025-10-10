using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Extensions.SharePointFileSystemProvider
{
	/// <summary>
	/// Custom options for the <see cref="FileSystemProvider"/>.
	/// </summary>
	public class FileSystemProviderOptions 
	{
		public string RootPath { get; set; }
		public string ConnectionString { get; set; }

    public string TenantId { get; set; }
    public string ClientId { get; set; }
    public string ClientSecret { get; set; }
  }
}

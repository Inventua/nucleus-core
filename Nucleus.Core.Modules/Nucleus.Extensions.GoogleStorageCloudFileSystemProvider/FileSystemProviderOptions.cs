using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Extensions.GoogleStorageCloudFileSystemProvider
{
	/// <summary>
	/// Custom options for the <see cref="FileSystemProvider"/>.
	/// </summary>
	public class FileSystemProviderOptions 
	{
    public string ProjectId { get; set; }

    public string CredentialsFile { get; set; }

    public string ServiceUrl { get; set; } = "https://storage.googleapis.com/";

		public string RootPath { get; set; }
	}
}

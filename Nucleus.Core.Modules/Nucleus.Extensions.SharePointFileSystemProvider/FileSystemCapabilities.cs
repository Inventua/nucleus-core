using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Extensions.SharePointFileSystemProvider
{
	internal class FileSystemCapabilities
	{

		internal static FileSystemItemCapabilities Root = new FileSystemItemCapabilities()
		{
			CanHaveFolders = false,
			CanStoreFiles = false,
			CanRename = false,
			CanDelete = false
		};


		internal static FileSystemItemCapabilities Site = new FileSystemItemCapabilities()
		{
			CanHaveFolders = false,
      CanStoreFiles = false,
			CanRename = false,
			CanDelete = false
		};

    internal static FileSystemItemCapabilities Drive = new FileSystemItemCapabilities()
    {
      CanHaveFolders = false,
      CanStoreFiles = false,
      CanRename = false,
      CanDelete = false
    };

    internal static FileSystemItemCapabilities Folder = new FileSystemItemCapabilities()
		{
			CanStoreFiles = true,
			CanRename = true,
			CanDelete = true,
			CanDirectLink = false
		};

		internal static FileSystemItemCapabilities File = new FileSystemItemCapabilities()
		{
			CanStoreFiles = false,
			CanRename = true,
			CanDelete = true,
			CanDirectLink = false
		};
	}
}

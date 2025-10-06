using System;

namespace Nucleus.Abstractions.Models.FileSystem
{
	///// <summary>
	///// Specifies whether the file system item is a folder or file
	///// </summary>
	//public enum ItemTypes
	//{
	//	/// <summary>
	//	/// Specifies that the file system item is a folder
	//	/// </summary>
	//	Folder=0,
	//	/// <summary>
	//	/// Specifies that the file system item is a file
	//	/// </summary>
	//	File = 1
	//}

	/// <summary>
	/// Represents an item (file or folder) stored in a file system.
	/// </summary>
	public class FileSystemItem : ModelBase
	{
		/// <summary>
		/// Id of database reference for the file system item
		/// </summary>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets whether the user has selected this item on-screen.
		/// </summary>
		public Boolean IsSelected { get; set; }

		/// <summary>
		/// The file system provider name
		/// </summary>
		public string Provider { get; set; }

		/// <summary>
		/// The path of the file system item.  Path formats are defined by the relevant FileSystemProvider
		/// </summary>
		public string Path { get; set; }

		/// <summary>
		/// The path of the file system item's parent.  Path formats are defined by the relevant FileSystemProvider.  The format of a path
		/// for a "root" item is defined by the relevant FileSystemProvider.
		/// </summary>
		public Folder Parent { get; set; }

		/// <summary>
		/// Display Name of the file system item.
		/// </summary>
		public string Name { get; set; }

    /// <summary>
		/// User-specified description of the file system item.
		/// </summary>
		public string Description { get; set; }

    /// <summary>
    /// Last modified date.
    /// </summary>
    public DateTime DateModified { get; set; }

		/// <summary>
		/// Capabilities of the file system item.
		/// </summary>
		/// <remarks>
		/// Some file system providers are not able to perform certain operations at certain levels of the file system (or at all).  This property
		/// returns an object which specifies which operations are available.
		/// </remarks>
		public FileSystemItemCapabilities Capabilities { get; set; }

    /// <summary>
		/// Data for folder and file items ares retrieved from the database, AND from the file system.  This function "merges" a Folder/File
		/// object which has been retrieved from the file system with one from the database by copying the fields that are only
		/// present in the database (that is, can't be retrieved from the file system).
		/// </summary>
		/// <param name="target"></param>
    public void CopyDatabaseValuesTo(FileSystemItem target)
    {
      target.Id = this.Id;
      target.Description = this.Description;
    }
  }
}

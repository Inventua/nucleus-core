using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Abstractions.Models
{
	/// <summary>
	/// Represents a site alias.
	/// </summary>
	/// <remarks>
	/// Sites can respond to more than one domain, or domain/pathbase combination.  A SiteAlias represnts a domain and pathbase combination which
	/// applies to a site.
	/// </remarks>
	public class SiteAlias : ModelBase
	{
    /// <summary>
    /// Specifies the action to take if a non-primary site alias is matched.
    /// </summary>
    public enum SiteAliasActions
    {
      /// <summary>
      /// if this alias is matched, redirect to the primary alias.
      /// </summary>
      [Display(Name ="Redirect to Primary Site Alias")] RedirectPrimary = 0,

      /// <summary>
      /// if this alias is matched, take no special action and use the requested url .
      /// </summary>
      [Display(Name ="No Action")] None = 1
    }

		/// <summary>
		/// Unique record identifier.
		/// </summary>
		public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the Site Alias.
		/// </summary>
		/// <remarks>
		/// The site alias is used to identify the site from a HTTP request.  The site alias is a domain name and optionally includes
		/// a PathBase, which is only available when using IIS, and is a virtual directory name.
		/// </remarks>
		[Required]
		public string Alias { get; set; }

    /// <summary>
    /// Specifies the action to take if a non-primary site alias is matched.
    /// </summary>
    public SiteAliasActions MappingAction { get; set; }

  }
}

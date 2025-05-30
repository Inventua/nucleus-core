using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace Nucleus.Abstractions.Models
{
	/// <summary>
	/// Represents a <see cref="Site"/>s User Profile Properties, which are the available values for a <see cref="User"/>'s profile.
	/// </summary>
	public class UserProfileProperty : ModelBase
	{
    /// <summary>
    /// User profile property data types
    /// </summary>
    public enum DataTypes
    {
      /// <summary>
      /// Single line text 
      /// </summary>
      Text = 10,
      /// <summary>
      /// Checkbox 
      /// </summary>
      Checkbox = 20,
      /// <summary>
      /// Multiple lines of text
      /// </summary>
      Multiline = 30,
      /// <summary>
      /// List 
      /// </summary>
      List = 40,
      /// <summary>
      /// Numeric
      /// </summary>
      Integer = 50,
      /// <summary>
      /// Date
      /// </summary>
      Date = 60,
      /// <summary>
      /// Datetime
      /// </summary>
      [Display(Name = "Date Time")]
      Datetime = 70
    }

    /// <summary>
    /// Unique record identifier.
    /// </summary>
    public Guid Id { get; set; }

		/// <summary>
		/// Gets or sets the display name for the user profile property.
		/// </summary>
		[Required]
		public string Name { get; set; }
		
		/// <summary>
		/// Gets or sets the help text for the user profile property.
		/// </summary>
		public string HelpText { get; set; }

#nullable enable
		/// <summary>
		/// Gets or sets the Type Uri for the user profile property.
		/// </summary>
		/// <remarks>
		/// If set, the Type Uri is used to set a Claim, which can be used by elements of the site, including core functions, modules and 
		/// other extensions.  The Type Uri can be null.
		/// </remarks>
		public string? TypeUri { get; set; }

		/// <summary>
		/// Gets or sets the sort order for the user profile property.
		/// </summary>
		/// <remarks>
		/// The user profile user interface displays user profile properties in the order specified by SortOrder.
		/// </remarks>
		public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the user profile property is mandatory or optional.
    /// </summary>
    /// <remarks>
    /// If set, the user profile property can be validated.
    /// </remarks>
    public Boolean IsRequired { get; set; } = false;

    /// <summary>
    /// Gets or sets whether the user profile property is visible.
    /// </summary>
    public Boolean IsVisible { get; set; } = true;

    /// <summary>
    /// Gets or sets the data type of the user profile property.
    /// </summary>
    public DataTypes DataType { get; set; } = DataTypes.Text;

    /// <summary>
    /// Gets or sets the maximum length of the user profile property.
    /// </summary>
    /// <remarks>
    /// 
    /// </remarks>
    public int? MaxLength { get; set; }

    /// <summary>
    /// Gets or sets the input type of the user profile property.
    /// </summary>
    /// <remarks>
    /// HTML element interactive control for accepting data for this user profile property.
    /// </remarks>
    public string? InputType { get; set; }

    /// <summary>
    /// Default value of user profile property
    /// </summary>
    public string? DefaultValue { get; set; }

    /// <summary>
    /// Gets or sets the identity of the list when the data type of the user profile property is set as a 'List'.
    /// </summary>
    public Guid? ValuesListId { get; set; }
    //public Nucleus.Abstractions.Models.List? ValuesList { get; set; }



    /// <summary>
    /// Gets or sets the category or group for this user profile property.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Gets or sets a validation rule as an expression for validating the user profile property data.
    /// </summary>
    public string? ValidationExpression { get; set; }
#nullable disable
  }
}

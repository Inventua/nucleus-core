using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Abstractions.Models.Configuration
{
  /// <summary>
  /// Class used to read settings for security headers. Security header options override the default behavior of SecurityHeadersMiddleware.
  /// </summary>
  public class SecurityHeader
	{
		/// <summary>
		/// Header name.
		/// </summary>
		public string Name { get; private set; }

		/// <summary>
		/// Header value.
		/// </summary> 
		public string Value { get; private set; }

	}
}

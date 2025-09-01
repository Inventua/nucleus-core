using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;

namespace Nucleus.Web.Admin.ViewModels
{	
	public class SiteGroupEditor 
	{		
		public SiteGroup SiteGroup { get; set; }
		public IEnumerable<Site> Sites { get; set; }
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Export;

namespace Nucleus.Web.Admin.ViewModels
{	
	public class SiteIndex
	{
		public IEnumerable<Site> Sites { get; set; }

    public string SelectedSiteTemplate { get; set; }
    public SelectList SiteTemplates { get; set; }

  }
}

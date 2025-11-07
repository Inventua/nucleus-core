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

		public IEnumerable<MainSite> Sites { get; set; }

    public string SelectedSiteTemplate { get; set; }
    public SelectList SiteTemplates { get; set; }

    public class MainSite
    {
      public Site Site { get; set; }
      public IEnumerable<Site> GroupSites { get; set; } = [];
    }
  }
}

namespace Nucleus.Abstractions.Models
{
  /// <summary>
  /// Encapsulates information about the current request.
  /// </summary>
  /// <remarks>
  /// Get a reference to the Context class by using dependency injection.  The class is populated by Nucleus.Core.LayoutPageRoutingMiddleware 
  /// and Nucleus.Core.LayoutModuleRoutingMiddleware and can be used in extensions.
  /// </remarks>
  public class Context
  {
    /// <summary>
    /// The site being accessed.
    /// </summary>
    public Site Site { get; private set; }

    /// <summary>
    /// The page being accessed.
    /// </summary>		
    public Page Page { get; private set; }

    /// <summary>
    /// The module being accessed.
    /// </summary>
    /// <remarks>
    /// This property is set when rendering a module's content and also when an extension route is used to call a module's controller 
    /// action, or to get the output of a single module only. It is NULL otherwise.  
    /// For module routes: Module routes contain a "mid" query string value to identify the module by id. This property is set by the ModuleRoutingMiddleware.
    /// For module content rendering: This property is set by the ModuleContentRenderer.
    /// </remarks>
    public PageModule Module { get; private set; }

    /// <summary>
    /// Represents parameters which are specified at the end of the local (page route) path.
    /// </summary>
    public LocalPath LocalPath { get; private set; } = new("");

    /// <summary>
		/// The page route which was matched to find the page.
		/// </summary>
		public PageRoute MatchedRoute { get; private set; }

    /// <summary>
    /// Set the Nucleus context for the current request.
    /// </summary>
    /// <param name="site"></param>
    /// <param name="page"></param>
    /// <param name="module"></param>
    /// <param name="localPath"></param>
    /// <param name="matchedRoute"></param>
    public void Set(Site site, Page page, PageModule module, LocalPath localPath, PageRoute matchedRoute)
    {
      this.Site = site;
      this.Page = page;
      this.Module = module;
      this.LocalPath = localPath;
      this.MatchedRoute = matchedRoute;
    }

    /// <summary>
    /// Set the Nucleus context for the current request.
    /// </summary>
    /// <param name="site"></param>
    /// <param name="page"></param>
    /// <param name="module"></param>
    public void Set(Site site, Page page, PageModule module)
    {
      this.Site = site;
      this.Page = page;
      this.Module = module;
    }

    /// <summary>
    /// Set the Nucleus context for the current request.
    /// </summary>
    /// <param name="page"></param>
    /// <param name="localPath"></param>
    /// <param name="matchedRoute"></param>
    public void Set(Page page, LocalPath localPath, PageRoute matchedRoute)
    {
      this.Page = page;
      this.LocalPath = localPath;
      this.MatchedRoute = matchedRoute;
    }

    /// <summary>
    /// Set the Nucleus context for the current request.
    /// </summary>
    /// <param name="site"></param>
    public void Set(Site site)
    {
      this.Site = site;
    }

    /// <summary>
    /// Set the Nucleus context for the current request.
    /// </summary>
    /// <param name="page"></param>
    public void Set(Page page)
    {
      this.Page = page;
    }
  }
}

using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;
using Nucleus.Modules.IFrame.Models;
using System;
using System.Text;

namespace Nucleus.Modules.IFrame.Controllers;

[Extension("IFrame")]
public class IFrameViewerController : Controller
{
  private Context Context { get; }
  private IPageModuleManager PageModuleManager { get; }

  public IFrameViewerController(Context Context, IPageModuleManager pageModuleManager)
  {
    this.Context = Context;
    this.PageModuleManager = pageModuleManager;
  }

  [HttpGet]
  public ActionResult Index()
  {
    ViewModels.Viewer viewModel = BuildViewModel();

    if (String.IsNullOrEmpty(viewModel.Url))
    {
      if (User.CanEditContent(this.Context.Site, this.Context.Page))
      {
        // un-configured module, admin user, display a warning
        return View("Viewer", BuildViewModel());
      }
      else
      {
        // un-configured module, regular user, return NoContent to prevent rendering of the module
        return new NoContentResult();
      }
    }
    else
    {
      StringBuilder cssStyle = new();

      // Scrolling
      if (viewModel.Scrolling != Settings.ScrollingOptions.Auto)
      {
        viewModel.FrameAttributes.Add("scrolling", Enum.GetName(typeof(Settings.ScrollingOptions), viewModel.Scrolling));
      }

      cssStyle.Add("width", string.IsNullOrEmpty(viewModel.Width) ? "100%" : viewModel.Width);

      if (!String.IsNullOrEmpty(viewModel.Height))
      {
        cssStyle.Add("height", viewModel.Height);
      }
      else
      {
        cssStyle.Add("flex", "1");
      }

      viewModel.FrameAttributes.Add("frameborder", "0");
      if (viewModel.Border)
      {
        cssStyle.Add("border", "1px solid");
      }

      if (!string.IsNullOrEmpty(viewModel.Name))
      {
        viewModel.FrameAttributes.Add("name", viewModel.Name);
      }

      if (!string.IsNullOrEmpty(viewModel.Title))
      {
        viewModel.FrameAttributes.Add("title", viewModel.Title);
      }

      if (cssStyle.Length > 0)
      {
        // render a <style> instead of adding a style attribute so that this module works with a 
        // Content-Security-Policy that disallows inline styles. The NonceTagHelper automatically adds 
        // a nonce attribute to <style> tags.
        string cssClass = $"_frame-{this.Context.Module.Id}";
        viewModel.CustomStyles = $".{cssClass} {{{cssStyle.ToString()}}}";
        viewModel.FrameAttributes.Add("class", cssClass);
      }

      return View("Viewer", viewModel);
    }
  }

  private ViewModels.Viewer BuildViewModel()
  {
    ViewModels.Viewer viewModel = new();

    viewModel.GetSettings(this.Context.Module);

    if (!String.IsNullOrEmpty(viewModel.Url) && Uri.TryCreate(viewModel.Url, UriKind.RelativeOrAbsolute, out Uri frameUri))
    {
      if (frameUri.IsAbsoluteUri)
      {
        string alias = frameUri.Host;
        if (frameUri.Port != 80 && frameUri.Port != 443)
        {
          alias += ":" + frameUri.Port;
        }
        if (!this.Context.Site.DefaultSiteAlias?.Alias.StartsWith(alias) == true)
        {          
          viewModel.IsExternalUrl = true;          
        }
      }
    }

    return viewModel;
  }
}
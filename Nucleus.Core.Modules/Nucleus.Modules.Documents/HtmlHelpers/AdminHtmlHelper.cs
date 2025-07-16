using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions;
using Nucleus.Extensions.Authorization;
using Nucleus.ViewFeatures;
using System;

namespace Nucleus.Modules.Documents.HtmlHelpers;

public static class AdminHtmlHelper
{
  public static IHtmlContent AddEditingControls(this IHtmlHelper htmlHelper, Guid Id)
  {
    Context context = htmlHelper.ViewContext.HttpContext.RequestServices.GetService<Context>();
    Boolean isEditing = htmlHelper.ViewContext.HttpContext.User.IsEditing(htmlHelper.ViewContext?.HttpContext, context.Site, context.Page, context.Module);

    if (isEditing)
    {
      IUrlHelper urlHelper = htmlHelper.ViewContext.HttpContext.RequestServices.GetService<IUrlHelperFactory>().GetUrlHelper(htmlHelper.ViewContext);

      TagBuilder editorBuilder = new("div");
      editorBuilder.AddCssClass("nucleus-inline-edit-controls nucleus-inline-edit-controls-visible justify-content-start");
      editorBuilder.InnerHtml.AppendHtml(context.Module.BuildEditButton("&#xe3c9;", "Edit", urlHelper.NucleusAction("Edit", "DocumentsSettings", "Documents", new { Id = Id }), null));

      return editorBuilder;
    }

    return null;
  }
}

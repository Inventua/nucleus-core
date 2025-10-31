using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Nucleus.ViewFeatures.HtmlContent;

/// <summary>
/// Renders a tab.
/// </summary>
/// <internal />
/// <hidden />
internal static class Tab
{
  internal static TagBuilder Build(ViewContext context, TagHelperContent content, object htmlAttributes)
  {
    TagBuilder outputBuilder = new("nav");
    TagBuilder listBuilder = new("ul");

    outputBuilder.MergeAttributes(htmlAttributes);

    listBuilder.AddCssClass("nav nav-tabs mt-1");
    listBuilder.Attributes.Add("role", "tablist");

    listBuilder.InnerHtml.AppendHtml(content);

    outputBuilder.InnerHtml.AppendHtml(listBuilder);

    return outputBuilder;
  }
}

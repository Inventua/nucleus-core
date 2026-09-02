using Markdig;
using Nucleus.Abstractions.Models;
using System;
using System.Collections.Generic;
using System.IO;

namespace Nucleus.Extensions;

/// <summary>
/// Content extensions.
/// </summary>
public static class ContentExtensions
{
  /// <summary>
  /// 
  /// </summary>
  public enum HtmlSanitizeStrictness
  {
    /// <summary>
    /// Allow most "safe" elements but do not allow the style attribute or any inline styles.  
    /// </summary>
    Standard = 0,

    /// <summary>
    /// Allow semantic and other common safe elements. Suitable for end-user generated content.
    /// </summary>
    Moderate = 10,

    /// <summary>
    /// Allow basic semantic elements only, suitable for multi-line content.
    /// </summary>
    Strict = 20,

    /// <summary>
    /// Allow basic formatting elements only, suitable for single lines of content.
    /// </summary>
    VeryStrict = 30
  }

  private readonly static Ganss.Xss.HtmlSanitizer StandardHtmlSanitizer = BuildStandardHtmlSanitizer();
  private readonly static Ganss.Xss.HtmlSanitizer ModerateHtmlSanitizer = BuildModerateHtmlSanitizer();
  private readonly static Ganss.Xss.HtmlSanitizer StrictHtmlSanitizer = BuildStrictHtmlSanitizer();
  private readonly static Ganss.Xss.HtmlSanitizer VeryStrictHtmlSanitizer = BuildVeryStrictHtmlSanitizer();

  private readonly static Ganss.Xss.HtmlSanitizer SvgSanitizer = BuildSvgSanitizer();

  private readonly static MarkdownPipeline MarkdownPipeline = new Markdig.MarkdownPipelineBuilder()
    .UseAdvancedExtensions()
    .UsePipeTables()
    .UseAutoIdentifiers()
    .UseFootnotes()
    .UseGridTables()
    .UseBootstrap()
    .EnableTrackTrivia()
    .UseGenericAttributes()
    .Build();

  private class DefaultReverseMarkdownConfig : ReverseMarkdown.Config
  {
    public DefaultReverseMarkdownConfig()
    {
      this.Formatting.SuppressDivNewlines = true;
      this.Formatting.CleanupSpaces = true;
    }
  }

  private static readonly DefaultReverseMarkdownConfig ReverseMarkdownConfig = new()
  {
  };

  /// <summary>
  /// Convert a <see cref="Content"/> object's <see cref="Content.Value"/> to the format specified by <paramref name="targetContentType"/>. 
  /// This function changes the values of the <see cref="Content.Value"/> and <see cref="Content.ContentType"/> properties in the specified 
  /// <see cref="Content"/> object.
  /// </summary>
  /// <param name="content"></param>
  /// <param name="targetContentType"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  /// <remarks>
  /// This function supports convertion to and from text/html, text/markdown and text/plain.
  /// </remarks>
  public static Content ConvertTo(this Content content, string targetContentType)
  {
    switch (targetContentType)
    {
      case "text/markdown":
        content.Value = ToMarkdown(content);
        break;

      case "text/html":
        content.Value = ToHtml(content);
        break;

      case "text/plain":
        content.Value = ToText(content);
        break;

      default:
        throw new InvalidOperationException($"Unsupported target type '{targetContentType}'.");
    }

    content.ContentType = targetContentType;

    return content;
  }

  /// <summary>
  /// Convert the specified content to Html.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  public static string ToHtml(this Content content)
  {
    return ToHtml(content.Value, content.ContentType);
  }

  /// <summary>
  /// Return a string containing the conversion of the specified <see cref="Content"/> object's <see cref="Content.Value"/> to Html.
  /// </summary>
  /// <param name="content"></param>
  /// <param name="fromContentType">MIME type of the original content.</param>
  /// <returns>The converted content string.</returns>
  /// <remarks>
  /// The contentType can be text/markdown or text/plain.  All other content type values are treated as text/html and
  /// are not converted.
  /// </remarks>
  public static string ToHtml(this string content, string fromContentType)
  {
    if (String.IsNullOrEmpty(content)) return "";

    switch (fromContentType)
    {
      case "text/markdown":
        return Markdown.ToHtml(content, MarkdownPipeline);

      case "text/plain":
        // replace double-line feeds with two <br> elements so that paragraphs work. Single line feeds get removed as they are
        // interpreted as being for ease of editing rather than intended for display.
        return content
          .Replace("\r\n", "\n")
          .Replace("\r", "\n")
          .Replace("  \n", "<br /><br />")
          .Replace("\n\n", "<br /><br />")
          .Replace("\n", "");

      default:  // "text/html"
        return content;
    }
  }

  /// <summary>
  ///  Return a string containing the conversion of the specified <see cref="Content"/> object's <see cref="Content.Value"/> to Markdown.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  public static string ToMarkdown(this Content content)
  {
    return ToMarkdown(content.Value, content.ContentType);
  }

  /// <summary>
  /// Converts the specified string content to Markdown. 
  /// </summary>
  /// <param name="content"></param>
  /// <param name="fromContentType">MIME type of the original content.</param>
  /// <returns>The converted content string.</returns>
  /// <remarks>
  /// The contentType can be text/html or text/plain.  All other content type values are treated as text/markdown and
  /// are not converted.
  /// </remarks>
  public static string ToMarkdown(this string content, string fromContentType)
  {
    if (String.IsNullOrEmpty(content)) return "";

    switch (fromContentType)
    {
      case "text/markdown":
        return content;

      case "text/html":
        ReverseMarkdown.Converter reverseMarkdownConverter = new(ReverseMarkdownConfig);
        return reverseMarkdownConverter.Convert(content);

      case "text/plain":
        // to convert plain text to markdown we dont have to do anything
        return content;

      default:  // "text/markdown"
        return content;
    }
  }

  /// <summary>
  ///  Return a string containing the conversion of the specified <see cref="Content"/> object's <see cref="Content.Value"/> to plain text.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  public static string ToText(this Content content)
  {
    return ToText(content.Value, content.ContentType);
  }

  /// <summary>
  /// Convert the specified string content to plain text.
  /// </summary>
  /// <param name="content"></param>
  /// <param name="fromContentType">MIME type of the original content.</param>
  /// <returns>The converted content string.</returns>
  /// <remarks>
  /// The contentType can be text/markdown or text/html.  All other content type values are treated as text/plain and
  /// are not converted.
  /// </remarks>
  public static string ToText(this string content, string fromContentType)
  {
    if (String.IsNullOrEmpty(content)) return "";

    switch (fromContentType)
    {
      case "text/plain":
        // to convert plain text to markdown we dont have to do anything
        return content;

      case "text/markdown":
        // to convert markdown to plain text, we render as HTML first then convert the results to plain text. The Markdig.Markdown.ToPlainText
        // can also do this, but loses line breaks
        return ToText(ToHtml(content, fromContentType), "text/html");

      case "text/html":
        HtmlAgilityPack.HtmlDocument doc = new();
        doc.OptionWriteEmptyNodes = true;
        doc.LoadHtml(content.Replace("</p>", "</p>\n"));
        return doc.DocumentNode.InnerText;

      default:  // "text/plain"
        return content;
    }
  }


  /// <summary>
  /// Sanitize the Html in content.Value.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  /// <remarks>
  /// If the ContentType of the Content object is not "text/html", this function does nothing and returns the 
  /// passed-in content object, unchanged.
  /// </remarks>
  public static Content SanitizeHtml(this Content content)
  {
    if (content.ContentType == "text/html")
    {
      content.Value = SanitizeHtml(content.Value);
    }
    
    return content;
  }

  /// <summary>
  /// Build a HtmlSanitizer which removes unsafe markup but allows as much as possible.
  /// </summary>
  /// <returns></returns>
  private static Ganss.Xss.HtmlSanitizer BuildStandardHtmlSanitizer()
  {
    Ganss.Xss.HtmlSanitizer sanitizer = new();

    // allow use of the class attribute
    sanitizer.AllowedAttributes.Add("class");
    // allow all classes
    sanitizer.AllowedClasses.Clear();
    // prevent inline styles
    sanitizer.AllowedAttributes.Remove("style");
    // allow mailto urls
    sanitizer.AllowedSchemes.Add("mailto");

    return sanitizer;
  }

  /// <summary>
  /// Build a HtmlSanitizer which removes unsafe markup and allows a subset of supported markup, suitable for 
  /// multi-line content which was generated by an end user.
  /// </summary>
  /// <returns></returns>
  private static Ganss.Xss.HtmlSanitizer BuildModerateHtmlSanitizer()
  {
    Ganss.Xss.HtmlSanitizer sanitizer = BuildStrictHtmlSanitizer();

    // allow use of the class attribute
    sanitizer.AllowedAttributes.Add("class");

    // allow all classes
    sanitizer.AllowedClasses.Clear();

    // prevent inline styles
    sanitizer.AllowedAttributes.Remove("style");

    // allow mailto urls. http/https are allowed by default.
    sanitizer.AllowedSchemes.Add("mailto");

    // allow links
    sanitizer.AllowedTags.Add("a");
    sanitizer.AllowedAttributes.Add("href");

    return sanitizer;
  }

  /// <summary>
  /// Build a HtmlSanitizer which removes unsafe markup and allows a subset of supported markup, suitable for 
  /// simple multi-line content.
  /// </summary>
  /// <remarks>
  /// Allows p, span, div, h1-h6, br, hr, ul, ol, li, table, code, blockquote, as well as the simple formatting 
  /// elements allowed by the VeryStrict sanitizer, b, strong, u, del, s, i, em, sub, sup, small.
  /// </remarks>
  /// <returns></returns>
  private static Ganss.Xss.HtmlSanitizer BuildStrictHtmlSanitizer()
  {
    Ganss.Xss.HtmlSanitizer sanitizer = BuildVeryStrictHtmlSanitizer();

    sanitizer.AllowedTags.Add("p");     // paragraph
    sanitizer.AllowedTags.Add("span");
    sanitizer.AllowedTags.Add("div");

    sanitizer.AllowedTags.Add("h1");
    sanitizer.AllowedTags.Add("h2");
    sanitizer.AllowedTags.Add("h3");
    sanitizer.AllowedTags.Add("h4");
    sanitizer.AllowedTags.Add("h5");
    sanitizer.AllowedTags.Add("h6");

    sanitizer.AllowedTags.Add("br");
    sanitizer.AllowedTags.Add("hr");    // line breaks

    sanitizer.AllowedTags.Add("ul");
    sanitizer.AllowedTags.Add("ol");
    sanitizer.AllowedTags.Add("li");

    sanitizer.AllowedTags.Add("table");
    sanitizer.AllowedTags.Add("code");
    sanitizer.AllowedTags.Add("blockquote");
    sanitizer.AllowedTags.Add("pre");

    return sanitizer;
  }


  /// <summary>
  /// Build an HtmlSanitizer which supports a very limited set of elements, suitable for single lines content like module 
  /// titles, headings and similar.
  /// </summary>
  /// <remarks>
  /// Allows b, strong, u, del, s, i, em, sub, sup, small.
  /// </remarks>
  /// <returns></returns>
  private static Ganss.Xss.HtmlSanitizer BuildVeryStrictHtmlSanitizer()
  {
    Ganss.Xss.HtmlSanitizer sanitizer = new();

    // allow only simple formatting elements.
    sanitizer.AllowedTags.Clear();

    sanitizer.AllowedTags.Add("strong"); 
    sanitizer.AllowedTags.Add("b");     // bold

    sanitizer.AllowedTags.Add("u");     // underline

    sanitizer.AllowedTags.Add("del");
    sanitizer.AllowedTags.Add("s");     // strikethrough

    sanitizer.AllowedTags.Add("i");    
    sanitizer.AllowedTags.Add("em");    // italic
    
    sanitizer.AllowedTags.Add("sub");   // subscript
    sanitizer.AllowedTags.Add("sup");   // superscript

    sanitizer.AllowedTags.Add("small"); // small text    

    // a completely empty AllowedAttributes list allows all attributes (which we want to prevent), so we add a
    // benign one back in.
    sanitizer.AllowedAttributes.Clear();
    sanitizer.AllowedAttributes.Add("aria-label");

    return sanitizer;
  }


  /// <summary>
  /// Build a HtmlSanitizer which removes unsafe markup from SVG content.
  /// </summary>
  /// <returns></returns>
  private static Ganss.Xss.HtmlSanitizer BuildSvgSanitizer()
  {
    Ganss.Xss.HtmlSanitizer sanitizer = new();

    List<string> svgTags = new()
    {
      "svg", "path", "g", "circle", "rect", "line", "polyline",
      "polygon", "ellipse", "text", "tspan", "defs", "use", "clipPath",
      "filter", "linearGradient", "radialGradient", "stop", "mask"
    };

    sanitizer.AllowedTags.Clear();
    foreach (string tag in svgTags)
    {
      sanitizer.AllowedTags.Add(tag);
    }

    List<string> svgAttributes = new()
    {
      "xmlns", "xmlns:xlink",
      "width", "height", "viewBox", "fill", "stroke", "stroke-width",
      "d", "cx", "cy", "r", "x", "y", "x1", "y1", "x2", "y2", "opacity",
      "transform", "points", "clip-path", "id", "class", "gradientUnits", "filterUnits",
      "title", "desc", "role", "aria-label"
    };

    sanitizer.AllowedAttributes.Clear();

    foreach (string attr in svgAttributes)
    {
      sanitizer.AllowedAttributes.Add(attr);
    }

    return sanitizer;
  }

  /// <summary>
  /// Sanitize the specified Html string.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  public static string SanitizeHtml(this string content)
  {
    return SanitizeHtml(content, HtmlSanitizeStrictness.Standard);
  }


  /// <summary>
  /// Sanitize the specified Html string.
  /// </summary>
  /// <param name="content"></param>
  /// <param name="strictness"></param>
  /// <returns></returns>
  public static string SanitizeHtml(this string content, HtmlSanitizeStrictness strictness)
  {
    if (string.IsNullOrEmpty(content)) return content;

    Ganss.Xss.HtmlSanitizer sanitizer;

    switch (strictness)
    {
      case HtmlSanitizeStrictness.Standard:
        sanitizer = StandardHtmlSanitizer;
        break;

      case HtmlSanitizeStrictness.Moderate:
        sanitizer = ModerateHtmlSanitizer;
        break;

      case HtmlSanitizeStrictness.Strict:
        sanitizer= StrictHtmlSanitizer;
        break;

      case HtmlSanitizeStrictness.VeryStrict:
        sanitizer = VeryStrictHtmlSanitizer;
        break;

      default:
        throw new InvalidOperationException($"Unsupported strictness value '{strictness}'.");
    }

    return sanitizer.Sanitize(content);
  }

  /// <summary>
  /// Sanitize the specified Html string.
  /// </summary>
  /// <param name="content"></param>
  /// <returns></returns>
  public static System.IO.Stream SanitizeSvg(this System.IO.Stream content)
  {
    if (content.CanSeek)
    {
      content.Position = 0;
    }

    using StreamReader reader = new(content);
    
    string svgContent = reader.ReadToEnd();
    string svgSanitized = SvgSanitizer.Sanitize(svgContent);
    
    MemoryStream output = new(System.Text.Encoding.UTF8.GetBytes(svgSanitized));
    output.Position = 0;

    return output;
  }
}



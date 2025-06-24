using System.ComponentModel.DataAnnotations;

namespace Nucleus.Abstractions.Models.ClientResources;

/// <summary>
/// Represents the allowed sources (for Content Security Policy) for a request. Extension views 
/// use @Html.AddAllowedSource to add allowed sources for a page.
/// </summary>
public class AllowedSource
{
  /// <summary>
  /// Represents the type of source allowed by the Content Security Policy (CSP).
  /// </summary>
  public enum AllowedSourceTypes
  {
    /// <summary>
    /// Specifies the source for all content types, such as scripts, styles, images, etc.
    /// </summary>
    [Display(Name = "default-src")]
    DefaultSrc,

    /// <summary>
    /// Specifies the source for scripts, such as those used in script tags or inline scripts.
    /// </summary>
    [Display(Name = "child-src")]
    ChildSrc,

    /// <summary>
    /// Specifies the source for connections, such as those used in WebSockets or EventSource connections.
    /// </summary>
    [Display(Name = "connect-src")]
    ConnectSrc,

    /// <summary>
    /// Specifies the source for frames, such as those used in frame tags or other frame elements.
    /// </summary>
    [Display(Name = "frame-src")]
    FrameSrc,

    /// <summary>
    /// Specifies the source for frames, such as those used in iframe tags or other frame elements.
    /// </summary>
    [Display(Name = "frame-ancestors")]
    FrameAncestors,

    /// <summary>
    /// Specifies the source for fonts, such as those used in @font-face rules or inline font styles.
    /// </summary>
    [Display(Name = "font-src")]
    FontSrc,

    /// <summary>
    /// Specifies the source for scripts, such as those used in script tags or inline scripts.
    /// </summary>
    [Display(Name = "script-src")]
    ScriptSrc,

    /// <summary>
    /// Specifies the source for inline scripts, such as those applied directly to HTML elements via the script attribute.
    /// </summary>
    [Display(Name = "script-src-attr")]
    ScriptSrcAttr,

    /// <summary>
    /// Specifies the source for stylesheets, such as those used in link tags or inline styles.
    /// </summary>
    [Display(Name = "style-src")]
    StyleSrc,

    /// <summary>
    /// Specifies the source for inline styles, such as those applied directly to HTML elements via the style attribute.
    /// </summary>
    [Display(Name = "style-src-attr")]
    StyleSrcAttr,

    /// <summary>
    /// Specifies the source for images, such as those used in img tags or CSS backgrounds.
    /// </summary>
    [Display(Name = "img-src")]
    ImgSrc,

    /// <summary>
    /// Specifies the source for object elements, such as Flash or Java applets.
    /// </summary>
    [Display(Name = "object-src")]
    ObjectSrc,

    /// <summary>
    /// Specifies the source for media files, such as audio and video.
    /// </summary>
    [Display(Name = "media-src")]
    MediaSrc
  }

  /// <summary>
  /// Represents the type of a source allowed by the Content Security Policy (CSP).
  /// </summary>
  public AllowedSourceTypes Type { get; set; }

  /// <summary>
  /// The URL of the allowed source, which can be a specific URL or a wildcard pattern.
  /// </summary>
  public string Url { get; set; }

}

namespace Nucleus.Modules.StaticContent.Models;

internal class RenderedContent
{
  public string Content { get; }

  public RenderedContent(string content)
  {
    this.Content = content;
  }
}

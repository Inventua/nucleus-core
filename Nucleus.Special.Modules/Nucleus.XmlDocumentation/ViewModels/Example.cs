using Nucleus.Abstractions.Models;

namespace Nucleus.XmlDocumentation.ViewModels;

public class Example
{
  public Page Page { get; set; }
  public Nucleus.XmlDocumentation.Models.Serialization.Example Content { get; set; }

  public Example(Page page, Nucleus.XmlDocumentation.Models.Serialization.Example example)
  {
    this.Page = page;
    this.Content = example;
  }
}

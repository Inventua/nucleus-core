namespace Nucleus.XmlDocumentation.Models.Serialization;

public class Example
{
  [System.Xml.Serialization.XmlElement("code", typeof(Code))]
  [System.Xml.Serialization.XmlText(typeof(string))]
  public object[] Items { get; set; }
}

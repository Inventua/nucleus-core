using System.Text.Json;
using System.Text.Json.Serialization;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="PageModule"/> objects.  
/// </summary>
public class PageModuleConverter : BasicEntityConverterBase<PageModule>
{
  public override void SerializeKeyOnly(Utf8JsonWriter writer, PageModule value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }
  public override void SerializeFull(Utf8JsonWriter writer, PageModule value, JsonSerializerOptions options)
  {
    PageModule copy = base.Copy(value);

    // remove unwanted (for change tracking serialization) properties
    copy.Permissions = null;
    copy.ModuleDefinition = null;

    base.SerializeFull(writer, copy, options);

  }
}
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="Page"/> objects.  
/// </summary>
public class PageConverter : BasicEntityConverterBase<Page>
{
  private static JsonSerializerOptions FullSerializerOptions;

  public PageConverter()
  {
    FullSerializerOptions = new(TrackedChangeExtensions.SerializerOptions);

    // Exclude this converter to prevent infinite recursion/stack overflow
    foreach (JsonConverter converter in FullSerializerOptions.Converters)
    {
      if (converter.GetType() == this.GetType())
      {
        FullSerializerOptions.Converters.Remove(converter);
        break;
      }
    }
  }

  public override void SerializeKeyOnly(Utf8JsonWriter writer, Page value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }

  public override void SerializeFull(Utf8JsonWriter writer, Page value, JsonSerializerOptions options)
  {
    Page copy = base.Copy(value);

    // remove unwanted (for change tracking serialization) properties
    copy.Permissions = null;
    copy.Modules = null;
        
    base.SerializeFull(writer, copy, options);
  }
}
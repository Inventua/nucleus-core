using System;
using System.Text.Json;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="ListItem"/> objects.  Serializes only the <see cref="ListItem.Id"/> property. If 
/// the <see cref="ListItem.Id"/> is <see cref="Guid.Empty"/>, write an empty object.
/// </summary>
/// <remarks>
/// ListItem objects are often used as "Category" properties of other objects. When tracking changes to those objects, we 
/// are only interested in the Id.
/// </remarks>
public class ListItemConverter : BasicEntityConverterBase<ListItem>
{
  public override void SerializeKeyOnly(Utf8JsonWriter writer, ListItem value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }

  //public override void Serialize(Utf8JsonWriter writer, ListItem value, SerializationMode mode, JsonSerializerOptions options)
  //{
  //  writer.WriteStartObject();
  //  writer.WriteString("Id", value.Id.ToString());

  //  if (mode == BasicEntityConverterBase<ListItem>.SerializationMode.Full)
  //  {
  //    writer.WriteString("Name", value.Name);
  //  }

  //  writer.WriteEndObject();
  //}
}
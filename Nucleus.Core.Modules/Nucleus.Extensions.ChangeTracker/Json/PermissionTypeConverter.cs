using System;
using System.Text.Json;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="ListItem"/> objects.  Serializes only the <see cref="ListItem.Id"/> property. If 
/// the <see cref="ListItem.Id"/> is <see cref="Guid.Empty"/>, write an empty object.
/// </summary>
public class PermissionTypeConverter : BasicEntityConverterBase<PermissionType>
{
  public override void SerializeKeyOnly(Utf8JsonWriter writer, PermissionType value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }
}
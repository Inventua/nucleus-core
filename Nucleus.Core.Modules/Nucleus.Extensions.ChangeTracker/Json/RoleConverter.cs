using System;
using System.Text.Json;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="Role"/> objects.  Serializes only the <see cref="Role.Id"/> property. 
/// </summary>
public class RoleConverter : BasicEntityConverterBase<Role>
{
  
  public override void SerializeKeyOnly(Utf8JsonWriter writer, Role value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }
}
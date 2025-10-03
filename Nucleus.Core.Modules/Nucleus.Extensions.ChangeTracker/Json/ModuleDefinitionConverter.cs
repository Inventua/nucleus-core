using System.Text.Json;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="ModuleDefinition"/> objects.  Serializes only the <see cref="Role.Id"/> property. 
/// </summary>
public class ModuleDefinitionConverter : BasicEntityConverterBase<ModuleDefinition>
{
  
  public override void SerializeKeyOnly(Utf8JsonWriter writer, ModuleDefinition value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }
}
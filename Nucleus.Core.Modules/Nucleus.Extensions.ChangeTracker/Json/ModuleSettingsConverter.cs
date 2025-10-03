using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;

namespace Nucleus.Extensions.ChangeTracker.Json;
internal class ModuleSettingsConverter : JsonConverter<List<ModuleSetting>>
{
  public override List<ModuleSetting> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    throw new NotImplementedException();
  }

  public override void Write(Utf8JsonWriter writer, List<ModuleSetting> value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    foreach (ModuleSetting setting in value)
    {
      writer.WriteString(setting.SettingName, setting.SettingValue);
    }
    writer.WriteEndObject();
  }
}

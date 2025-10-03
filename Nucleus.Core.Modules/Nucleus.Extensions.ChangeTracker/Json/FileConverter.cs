using System;
using System.Text.Json;
using Nucleus.Abstractions.Models.FileSystem;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// JSON converter for <see cref="File"/> objects.  Serializes only the <see cref="File.Id"/> property. If 
/// the <see cref="File.Id"/> is <see cref="Guid.Empty"/>, write an empty object.
/// </summary>
public class FileConverter : BasicEntityConverterBase<File>
{
  public override void SerializeKeyOnly(Utf8JsonWriter writer, File value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());
    writer.WriteEndObject();
  }

  /// <summary>
  /// Custom serialization for changes to <see cref="File"/> objects. We do not serialize the parent object because the path property
  /// services that purpose.
  /// </summary>
  /// <param name="writer"></param>
  /// <param name="value"></param>
  /// <param name="mode"></param>
  /// <param name="options"></param>
  public override void SerializeFull(Utf8JsonWriter writer, File value, JsonSerializerOptions options)
  {
    writer.WriteStartObject();
    writer.WriteString("Id", value.Id.ToString());

    writer.WriteString("Name", value.Name);

    writer.WriteString("Provider", value.Provider);
    writer.WriteString("Path", value.Path);

    if (value.Size != 0)
    {
      writer.WriteNumber("Size", value.Size);
    }

    if (value.Height.HasValue)
    {
      writer.WriteNumber("Height", value.Height.Value);
    }

    if (value.Width.HasValue)
    {
      writer.WriteNumber("Width", value.Width.Value);
    }

    writer.WriteString("DirectUrl", value.DirectUrl);

    if (value.DirectUrlExpiry.HasValue)
    {
      writer.WriteString("DirectUrlExpiry", value.DirectUrlExpiry.Value);
    }
    else
    {
      writer.WriteNull("DirectUrlExpiry");
    }
    writer.WriteString("RawUri", value.RawUri);


    writer.WriteEndObject();
  }
}
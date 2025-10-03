using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Nucleus.Extensions.ChangeTracker.Json;

/// <summary>
/// Base class for "basic"" JSON converters which serialize only the Id property of an object unless the object is the root object being 
/// serialized. If the Id is set to Guid.Empty, write an empty object. 
/// </summary>
/// <remarks>
/// We write an empty object when the Id is Guid.Empty because the Guid.Empty value is used to represent "no value". We cannot omit
/// the value entirely (respecting JsonIgnoreCondition.WhenWritingNull) because the serializer has already written the property name before 
/// it calls the converter.
/// </remarks>
public abstract class BasicEntityConverterBase<T> : JsonConverter<T>
{   
  public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    throw new NotImplementedException();
  }

  public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
  {
    
    if (writer.CurrentDepth == 0)
    {
      // the entity is the root object being serialized, serialize "full" version 
      SerializeFull(writer, value, options);
    }
    else
    {
      // the entity is a property of another object, serialize "key only" version
      SerializeKeyOnly(writer, value, options);
    }
  }

  private static JsonSerializerOptions CopySerializerSettings = new()
  {
    //ReferenceHandler = ReferenceHandler.IgnoreCycles,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    IgnoreReadOnlyFields = true,
    IgnoreReadOnlyProperties = true
  };

  protected T Copy(T value) 
  {
    string thisObject = JsonSerializer.Serialize(value, CopySerializerSettings);

    return JsonSerializer.Deserialize<T>(thisObject, CopySerializerSettings);
  }

  public abstract void SerializeKeyOnly(Utf8JsonWriter writer, T value, JsonSerializerOptions options);

  /// <summary>
  /// Serialize the object using the default serializer. Implementations can override this method to provide custom serialization.
  /// </summary>
  /// <param name="writer"></param>
  /// <param name="value"></param>
  /// <param name="options"></param>
  public virtual void SerializeFull(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
  {
    JsonSerializerOptions serializerOptions = new(options);

    // Exclude this converter to prevent infinite recursion/stack overflow
    foreach (JsonConverter converter in serializerOptions.Converters)
    {
      if (converter.GetType() == this.GetType())
      {
        serializerOptions.Converters.Remove(converter);
        break;
      }
    }

    JsonSerializer.Serialize(writer, value, serializerOptions);
  }  
}
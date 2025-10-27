using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.JsonDiffPatch;
using System.Text.Json.JsonDiffPatch.Diffs;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Nucleus.Abstractions.Models;
using Nucleus.Extensions.Authorization;
using Nucleus.Extensions.ChangeTracker.Models;

namespace Nucleus.Extensions.ChangeTracker;

internal static class TrackedChangeExtensions
{
  internal readonly static JsonSerializerOptions DefaultSerializerOptions = new()
  {
    WriteIndented = false,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    ReferenceHandler = ReferenceHandler.IgnoreCycles,
    Converters = { }
  };

  internal readonly static JsonSerializerOptions SerializerOptions;

  private readonly static JsonNodeOptions JsonNodeOptions = new()
  {
    PropertyNameCaseInsensitive = true
  };

  private readonly static JsonDiffOptions JsonDiffOptions = new()
  {
    SuppressDetectArrayMove = true,
    PropertyFilter = FilterProperties     
  };


  static TrackedChangeExtensions()
  {
    SerializerOptions = new(DefaultSerializerOptions);

    // add converters from Nucleus.Extensions.ChangeTracker.Json namespace
    foreach (Type converterType in GetConverters())
    {
      SerializerOptions.Converters.Add((JsonConverter)Activator.CreateInstance(converterType));
    }
  }

  /// <summary>
  /// Return the converters from the Nucleus.Extensions.ChangeTracker.Json namespace
  /// </summary>
  /// <returns></returns>
  private static IEnumerable<Type> GetConverters()
  {
    return typeof(TrackedChangeExtensions).Assembly
      .GetTypes()
      .Where(type => type.IsClass && !type.IsAbstract && type.Namespace == "Nucleus.Extensions.ChangeTracker.Json" && typeof(JsonConverter).IsAssignableFrom(type));
  }

  private static Boolean FilterProperties(string propertyName, JsonDiffContext context)
  {
    if (propertyName.Equals(nameof(ModelBase.DateChanged), StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }
    if (propertyName.Equals(nameof(ModelBase.ChangedBy), StringComparison.OrdinalIgnoreCase))
    {
      return false;
    }
    return true;
  }

  /// <summary>
  /// List of types to ignore when creating <see cref="TrackedChange"/> objects.
  /// </summary>
  private readonly static System.Type[] IgnoredTypes =
  [
    typeof(UserSession),  // user session values change frequently, we don't want to track them
    typeof(UserSecrets),  // user secrets are secret, we don't want to track them

    typeof(TrackedChange) // we don't want to track changes to TrackedChange objects
  ];

  private static JsonDocument Parse(object entity)
  {
    if (IgnoredTypes.Contains(entity.GetType()))
    {
      return null;
    }

    return JsonDocument.Parse(JsonSerializer.Serialize(entity, entity.GetType(), SerializerOptions));
  }

  /// <summary>
  /// Create a <see cref="TrackedChange"/> object for the specified entity. This method can return <see langword="null"/> if the entity 
  /// type is in the "ignored list".
  /// </summary>
  /// <param name="entity"></param>
  /// <param name="user"></param>
  /// <param name="type"></param>
  /// <returns></returns>
  public static TrackedChange CreateTrackedChange(Context context, object entity, ClaimsPrincipal user, TrackedChange.ChangeTypes type)
  {
    if (context.Site == null)
    {
      return null;
    }

    JsonDocument doc = Parse(entity);

    if (doc == null)
    {
      return null;
    }

    TrackedChange result = new();

    result.SiteId = context.Site.Id;

    // not all updates are to a page
    if (context.Page != null)
    {
      result.Page = new() { Id = context.Page.Id };
    }

    // not all updates are to a module
    if (context.Module != null)
    {
      result.Module = new() { Id = context.Module.Id };
    }

    result.EntityId = GetProperty("Id", doc, entity);
    result.EntityType = entity.GetType().FullName;

    result.ChangeType = type;
    result.Content = doc.RootElement.GetRawText();

    result.DateChanged = DateTime.UtcNow;

    if (user != null)
    {
      result.ChangedBy = new() { Id = user.GetUserId() };
    }
    else
    {

    }

    // if we can't derive an entity ID, we can't track the change
    if (result.EntityId == null)
    {
      return null;
    }

    return result;
  }

  /// <summary>
  /// Generate a summary string for the specified change for display.
  /// </summary>
  /// <param name="change"></param>
  /// <returns></returns>
  public static string Summary(this TrackedChange change)
  {
    string changeType = "";
    string notes = "";

    switch (change.ChangeType)
    {
      case TrackedChange.ChangeTypes.Create:
        changeType = "Created";
        break;

      case TrackedChange.ChangeTypes.Update:
        changeType = "Updated";
        if (change.Delta == null)
        {
          notes = " First tracked version.";
        }
        break;

      case TrackedChange.ChangeTypes.Delete:
        changeType = "Deleted";
        break;
    }

    // take the last part of EntityType (after the last dot)
    return $"{changeType} {change.EntityType.Split('.').Last()}{notes}";
  }

  /// <summary>
  /// Generate a description of the changes in the specified <see cref="TrackedChange"/> object.
  /// </summary>
  /// <param name="change"></param>
  /// <returns></returns>
  public static IEnumerable<PropertyChange> Changes(this TrackedChange change)
  {
    if (String.IsNullOrEmpty(change.Delta)) return [];

    List<PropertyChange> changes = new();

    JsonNode delta = JsonNode.Parse(change.Delta, JsonNodeOptions);
    foreach (KeyValuePair<string, JsonNode> item in delta.AsObject())
    {
      if (item.Value is JsonArray array)
      {
        if (array.Count == 2)
        {
          PropertyChange propertyChange = new()
          {
            Name = item.Key,
            OldValue = array[0]?.GetValue<string>(),
            NewValue = array[1]?.GetValue<string>()
          };

          changes.Add(propertyChange);
        }
      }
      else if (item.Value is JsonObject obj)
      {
        GetItemChanges(item.Key, obj, changes);
      }
    }
    

    return changes;
  }

  private static void GetItemChanges(string prefix, JsonObject value, List<PropertyChange> changes)
  {
    foreach (KeyValuePair<string, JsonNode> item in value.AsObject())
    {

      if (item.Key == "_t")
      {
        // skip
      }
      else
      {
        if (item.Value is JsonArray array)
        {
          if (array.Count == 2)
          {
            PropertyChange propertyChange = new()
            {
              Name = $"{prefix}:{item.Key}",
              OldValue = array[0]?.GetValue<string>(),
              NewValue = array[1]?.GetValue<string>()
            };

            changes.Add(propertyChange);
          }
        }

        else if (item.Value is JsonObject obj)
        {
          GetItemChanges($"{prefix}:{item.Key}", obj, changes);
        }
      }
    }
  }

  public static TrackedChange GenerateDelta(this TrackedChange change, TrackedChange previousChange)
  {
    if (previousChange == null || string.IsNullOrWhiteSpace(previousChange.Content))
    {
      // no previous change, or previous change has no content, so we can't generate a delta (this is the original tracked version)    
    }
    else
    {
      JsonNode before = JsonNode.Parse(previousChange.Content, JsonNodeOptions);
      JsonNode after = JsonNode.Parse(change.Content, JsonNodeOptions);

      JsonNode delta = before.Diff(after, JsonDiffOptions);

      if (delta == null || (delta as JsonArray)?.Count == 0)
      {
        // there are no changes between versions, set delta to null. The caller will generally use this as a signal to ingore
        // the event & not save a change
        change.Delta = null;
      }
      else
      {
        change.Delta = delta.ToJsonString(DefaultSerializerOptions);
      }
    }

    return change;
  }

  //private static System.Guid? GetProperty<Guid>(string propertyName, System.Text.Json.JsonDocument doc, object obj)
  //{
  //  return System.Guid.TryParse(GetProperty(propertyName, doc, obj), out System.Guid value) ? value : null;
  //}

  private static string GetProperty(string propertyName, System.Text.Json.JsonDocument doc, object obj)
  {
    // first, try getting the property from Json
    if (doc.RootElement.TryGetProperty(propertyName, out JsonElement element))
    {
      return element.GetString();
    }

    // if we can't get the property from Json, try reflection
    System.Reflection.PropertyInfo property = obj.GetType().GetProperty(propertyName);
    if (property != null)
    {
      var value = property.GetValue(obj);
      if (value != null)
      {
        return value.ToString();
      }
    }

    // can't get a value
    return null;
  }
}

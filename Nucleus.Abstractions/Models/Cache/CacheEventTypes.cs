using Nucleus.Abstractions.EventHandlers;

namespace Nucleus.Abstractions.Models.Cache.CacheEventTypes;

/// <summary>
/// Type representing a Cache Cleared operation (event).  This class has no methods or properties, it is used as a key for the <see cref="ISystemEventHandler&lt;TModel, TEvent&gt;"/> class.
/// </summary>
public class CacheCleared { }

/// <summary>
/// Type representing a cache "item removed" operation (event).  This class has no methods or properties, it is used as a key for the <see cref="ISystemEventHandler&lt;TModel, TEvent&gt;"/> class.
/// </summary>
public class CacheItemRemoved { }

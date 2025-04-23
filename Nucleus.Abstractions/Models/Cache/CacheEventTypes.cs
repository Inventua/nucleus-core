using Nucleus.Abstractions.EventHandlers;

namespace Nucleus.Abstractions.Models.Cache.CacheEventTypes;

/// <summary>
/// Type representing a Cache Clear operation (event).  This class has no methods or properties, it is used as a key for the <see cref="ISystemEventHandler&lt;TModel, TEvent&gt;"/> class.
/// </summary>
public class CacheClear { }

/// <summary>
/// Type representing a cache "item remove" operation (event).  This class has no methods or properties, it is used as a key for the <see cref="ISystemEventHandler&lt;TModel, TEvent&gt;"/> class.
/// </summary>
public class CacheItemRemove { }

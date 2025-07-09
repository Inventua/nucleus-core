using System;
using System.Collections.Generic;
using System.Linq;

namespace Nucleus.Modules.Documents;

public static class OrderByExtensions
{
  /// <summary>
  /// Applies a conditional transformation to a collection of elements.
  /// </summary>
  /// <typeparam name="T"></typeparam>
  /// <param name="elements"></param>
  /// <param name="condition"></param>
  /// <param name="thenCondition"></param>
  /// <param name="elseCondition"></param>
  /// <returns></returns>
  public static IOrderedEnumerable<T> OrderBy<T>(this IEnumerable<T> elements, Boolean condition, Func<IEnumerable<T>, IOrderedEnumerable<T>> thenCondition, Func<IEnumerable<T>, IOrderedEnumerable<T>> elseCondition)
  {
    return condition ? thenCondition(elements) : elseCondition(elements);
  }
}

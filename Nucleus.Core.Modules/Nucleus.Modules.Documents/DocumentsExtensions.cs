using System;
using System.Collections.Generic;

namespace Nucleus.Modules.Documents;

public static class DocumentsExtensions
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
  public static IEnumerable<T> IfThenElse<T>(
  this IEnumerable<T> elements,
  Func<bool> condition,
  Func<IEnumerable<T>, IEnumerable<T>> thenCondition,
  Func<IEnumerable<T>, IEnumerable<T>> elseCondition)
  {
    return condition()
        ? thenCondition(elements)
        : elseCondition(elements);
  }
}

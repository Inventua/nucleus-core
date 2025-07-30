using System.Collections.Generic;

namespace Nucleus.Abstractions.Conversion;

/// <summary>
/// Interface for token replacement services that can replace tokens in strings.
/// </summary>
public interface ITokenReplacementHandler
{
  /// <summary>
  /// Replaces tokens in the provided value.
  /// </summary>
  /// <param name="value"></param>
  /// <returns></returns>
  public string ReplaceTokens(string value);

  /// <summary>
  /// Lists all available tokens that can be replaced.
  /// </summary>
  /// <returns></returns>
  public IEnumerable<string> ListTokens();
}

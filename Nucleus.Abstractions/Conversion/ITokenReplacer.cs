using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Conversion;

/// <summary>
/// Interface for token replacement services that can replace tokens in strings.
/// </summary>
public interface ITokenReplacer
{
  /// <summary>
  /// Returns a replacement value for the specified token.
  /// </summary>
  /// <param name="token"></param>
  /// <param name="format"></param>
  /// <param name="defaultValue"></param>
  /// <returns>
  /// The returned value may be null - if the <paramref name="defaultValue"/> is null the return value can be null, and 
  /// <see cref="ITokenReplacer"/> implementations may return null for other reasons.
  /// </returns>
  /// <remarks>
  /// Callers should call <see cref="CanReplaceToken(string)"/> before calling ReplaceToken.
  /// Implementations of <see cref="ITokenReplacementHandler"/> should catch and handle exceptions thrown by this method, 
  /// so implementations of <see cref="ITokenReplacer"/> may throw exceptions.
  /// </remarks>
  /// <exception cref="InvalidOperationException">
  /// Thrown if the token is not handled by the ITokenReplacer.
  /// </exception>
  public string ReplaceToken(string token, string format, string defaultValue);

  /// <summary>
  /// Returns whether the token specified by <paramref name="token"/> can be replaced by the token replacer.
  /// </summary>
  /// <param name="token"></param>
  /// <returns></returns>
  public Boolean CanReplaceToken(string token);

  /// <summary>
  /// Lists all available tokens that can be replaced. This can be used for on-screen display in editor user interfaces.
  /// </summary>
  /// <returns></returns>
  public IEnumerable<string> ListTokens();
}

using System;

namespace Nucleus.Abstractions.Instrumentation;

/// <summary>
/// Tracks and captures resource utilization of the current process (CPU and memory usage).
/// </summary>
public interface IResourceMonitor
{
  /// <summary>
  /// Get the resource utilization of the current process over a specified time window, specified in seconds.
  /// </summary>
  /// <param name="seconds">
  /// CPU utilization sample window, in seconds. Must be greater than 1. Recomended: 5. If <paramref name="seconds"/> is 
  /// greater than the number of samples collected, the number of samples available are used to calculate the result. 
  /// </param>
  /// <returns></returns>
  /// <exception cref="ArgumentException"></exception>
  public ResourceUtilization GetUtilization(int seconds);
}

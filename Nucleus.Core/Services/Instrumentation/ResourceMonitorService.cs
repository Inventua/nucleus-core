using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.Extensions.Hosting;
using Nucleus.Abstractions.Instrumentation;

namespace Nucleus.Core.Services.Instrumentation;

/// <summary>
/// Tracks and captures resource utilization of the current process (CPU and memory usage).
/// </summary>
/// <remarks>
/// This is a replacement for the Microsoft.Extensions.Diagnostics.ResourceMonitoring.ResourceMonitorService, which 
/// was deprecated by Microsoft in .NET 9.
/// 
/// The CPU utilization calculation should be considered an approximation.
/// </remarks>
public class ResourceMonitorService : IHostedService, IResourceMonitor
{
  /// <summary>
  /// The interval at which the CPU utilization samples are collected, in seconds.
  /// </summary>
  private const int CPU_UTILIZATION_SAMPLE_INTERVAL = 1;

  /// <summary>
  /// Number of samples to retain for CPU utilization calculations.  The sample interval is one second, so this is effectively 
  /// the number of seconds to keep samples for.
  /// </summary>
  private const int CPU_UTILIZATION_SAMPLE_WINDOW_SIZE = 10;

  private ConcurrentQueue<TimeSpan> CpuUtilizationSamples { get; } = [];

  
  private Timer CpuUtilizationTimer { get; set; }
  private Process Process { get; set; }

  /// <inheritDoc />
  public Task StartAsync(System.Threading.CancellationToken cancellationToken)
  {
    this.Process = System.Diagnostics.Process.GetCurrentProcess();

    this.CpuUtilizationTimer = new(TimeSpan.FromSeconds(CPU_UTILIZATION_SAMPLE_INTERVAL));
    this.CpuUtilizationTimer.Elapsed += (sender, e) => CollectSample();
    this.CpuUtilizationTimer.Start();

    return Task.CompletedTask;
  }

  /// <inheritDoc />
  public Task StopAsync(System.Threading.CancellationToken cancellationToken)
  {
    this.CpuUtilizationTimer?.Stop();
    this.CpuUtilizationTimer?.Dispose();

    return Task.CompletedTask;
  }

  /// <summary>
  /// Stores a sample of the CPU utilization of the current process.
  /// </summary>
  private void CollectSample()
  {
    try
    {
      this.Process.Refresh();

      // store the total processor time of the process, which is the sum of user and privileged processor time
      this.CpuUtilizationSamples.Enqueue(this.Process.TotalProcessorTime);
            
      // discard the oldest sample if the sample queue is full
      if (this.CpuUtilizationSamples.Count > CPU_UTILIZATION_SAMPLE_WINDOW_SIZE) 
      {
        this.CpuUtilizationSamples.TryDequeue(out _);
      }
    }
    catch
    {
      // Ignore exceptions
    }
  }

  /// <summary>
  /// Get the resource utilization of the current process over a specified time window, specified in seconds.
  /// </summary>
  /// <param name="seconds">
  /// CPU utilization sample window, in seconds. Must be greater than 1. Recomended: 5. If <paramref name="seconds"/> is 
  /// greater than <see cref="CPU_UTILIZATION_SAMPLE_WINDOW_SIZE"/>, or is greater than the number of samples collected
  /// so far, the number of samples available are used to calculate the result. 
  /// </param>
  /// <returns></returns>
  /// <exception cref="ArgumentException"></exception>
  public ResourceUtilization GetUtilization(int seconds)
  {
    if (seconds <= 0)
    {
      throw new ArgumentException("Seconds must be greater than zero.");
    }

    return new ResourceUtilization(this.Process, CalculateCPUUsage(seconds));    
  }

  /// <summary>
  /// Calculate the CPU usage percentage for the process over a specified number of seconds, based 
  /// on the collected samples.
  /// </summary>
  /// <param name="windowSeconds"></param>
  /// <returns></returns>
  private double CalculateCPUUsage(int windowSeconds)
  {
    // we can only calculate CPU usage if we have more than one sample, otherwise the result
    // would be zero anyway.
    if (this.CpuUtilizationSamples.Count > 1)
    {
      // if there are less samples then requested, adjust to the number of samples available
      int sampleCount = this.CpuUtilizationSamples.Count < windowSeconds ? this.CpuUtilizationSamples.Count : windowSeconds;

      // this is equivalent to Last-First (within sample window)
      TimeSpan delta = this.CpuUtilizationSamples.Last() - this.CpuUtilizationSamples.ElementAt(this.CpuUtilizationSamples.Count - sampleCount);

      // usage = ([total processing time at start of sample] - [total processing time at end of sample]) / processor-count / (window-seconds * 1000 to get milliseconds) * (100 to get percentage)
      return delta.TotalMilliseconds / Environment.ProcessorCount / (sampleCount * 1000) * 100;
    }
    else
    {
      return 0;
    }
  }
}

//using System;
//using System.Diagnostics;

//namespace Nucleus.Core.Services.Instrumentation;

///// <summary>
///// Struct to return resource utilization data from <seealso cref="ResourceMonitorService.GetUtilization(int)"/>.
///// </summary>
//public readonly struct ResourceUtilization
//{
//  /// <summary>
//  /// The process start time in (UTC).
//  /// </summary>
//  public DateTime StartTime { get; }

//  /// <summary>
//  /// The CPU usage percentage of the process, calculated over the specified sample window.
//  /// </summary>
//  public double CpuUsedPercentage { get; }

//  /// <summary>
//  /// The amount of memory used by the process, in bytes.
//  /// </summary>
//  public long MemoryUsedInBytes { get; }

//  /// <summary>
//  /// The total available memory in the system, in bytes.
//  /// </summary>
//  public long TotalAvailableMemoryBytes { get; }

//  /// <summary>
//  /// The percentage of memory used by the process, calculated as (MemoryUsedInBytes / TotalAvailableMemoryBytes) * 100.
//  /// </summary>
//  public readonly double MemoryUsedPercentage
//  {
//    get
//    {
//      if (this.TotalAvailableMemoryBytes == 0)
//      {
//        return 0; // Avoid divide by zero
//      }
//      return (double)this.MemoryUsedInBytes / this.TotalAvailableMemoryBytes * 100;
//    }
//  }

//  /// <summary>
//  /// Create a new instance of <see cref="ResourceUtilization"/>.
//  /// </summary>
//  /// <param name="process"></param>
//  /// <param name="cpuUsedPercentage"></param>
//  public ResourceUtilization(Process process, double cpuUsedPercentage)
//  {
//    if (process == null) throw new ArgumentNullException(nameof(process));

//    process.Refresh();

//    this.StartTime = process.StartTime.ToUniversalTime();
//    this.CpuUsedPercentage = cpuUsedPercentage;
//    this.TotalAvailableMemoryBytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
//    this.MemoryUsedInBytes = process.WorkingSet64;
//  }
//}
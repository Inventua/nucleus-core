using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.TaskScheduler;
using Microsoft.AspNetCore.Http.Extensions;

namespace Nucleus.Core.Logging;

/// <summary>
/// The Text file logger writes log messages to files in the folder specified by Options.Path.  
/// </summary>
/// <remarks>
/// A Text file logger is created by the <see cref="TextFileLoggingProvider"/>.  Text file logs are
/// automatically deleted after 7 days.  Logging is configured in appSettings.json.
/// </remarks>
internal partial class TextFileLogger : ILogger
{

  [GeneratedRegex(LogFileConstants.LOGFILE_REGEX)]
  private static partial Regex LOG_FILE_REGEX();

  private const int MAX_QUEUE_SIZE = 100;

  private const Object nullState = null;

  private string Category { get; }

  private static DateTime? LastExpiredLogsCheckDate { get; set; }

  private IOptions<TextFileLoggerOptions> TextFileLoggerOptions { get; }
  private IExternalScopeProvider ScopeProvider { get; set; }
  private static System.Collections.Concurrent.ConcurrentQueue<string> Queue { get; } = new();
  
  private IHttpContextAccessor HttpContextAccessor { get; }
  private IOptions<MachineOptions> MachineOptions { get; }

  private readonly static SemaphoreSlim FileAccessSemaphore = new(1);

  public TextFileLogger(IHttpContextAccessor httpContextAccessor, string category, IOptions<TextFileLoggerOptions> textFileLoggerOptions, IOptions<MachineOptions> machineOptions, IExternalScopeProvider scopeProvider)
  {
    this.TextFileLoggerOptions = textFileLoggerOptions;
    this.MachineOptions = machineOptions;
    this.Category = category;
    this.HttpContextAccessor = httpContextAccessor;
    this.ScopeProvider = scopeProvider;
  }  

  public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
  {
    string message = null;

    if (IsEnabled(logLevel))
    {
      message = FormatMessage(logLevel, eventId, state, exception, formatter);

      if (FileAccessSemaphore.CurrentCount > 0)
      {
        try
        {
          if (FileAccessSemaphore.Wait(TimeSpan.FromMilliseconds(10)))
          {
            WriteQueue(); 
            WriteMessage(message);
          }
          else
          {
            Enqueue(message);
          }
        }
        catch (IOException)
        {
          // file can be in use if another process is reading it
          Enqueue(message);
        }
        finally
        {
          FileAccessSemaphore.Release();
        }
      }
      else
      {
        Enqueue(message);
      }
    }
  }

  /// <summary>
  /// Queue a message to be written to the log later.
  /// </summary>
  /// <param name="message"></param>
  /// <remarks>
  /// The queue is used when we can't write to the log file immediately because it is already in use.  The max queue size check 
  /// is to prevent excessive memory consumption if the log file is inaccessble for a reason other than that is is locked/in use.
  /// </remarks>
  private static void Enqueue(string message)
  {
    if (Queue.Count < MAX_QUEUE_SIZE)
    {
      Queue.Enqueue(message);
    }
  }

  private void WriteQueue()
  {
    while (Queue.TryDequeue(out string queuedMessage))
    {
      WriteMessage(queuedMessage);
    }
  }

  private void WriteMessage(string message)
  {
    // Log message to the standard log file location
    LogMessage(message);

    // If the log scope contains a <RunningTask>, log message to the scheduled task log file location

    // nullState isn't used for anything here.  The IExternalScopeProvider.ForEachScope method requires a TState & state object which allows
    // an object to be passed to the callback but we don't need a state object.

    this.ScopeProvider.ForEachScope<Object>((scope, state) =>
    {
      if (scope is RunningTask)
      {
        LogMessage(scope as RunningTask, message);
      }
    }, nullState);
  }

  private string FormatMessage<TState>(LogLevel logLevel, EventId _, TState state, Exception exception, Func<TState, Exception, string> formatter)
  {
    string requestInformation;

    if (this.HttpContextAccessor?.HttpContext?.User?.Identity?.IsAuthenticated == true)
    {
      requestInformation = $",{this.HttpContextAccessor?.HttpContext?.User?.Identity?.Name}";
    }
    else
    {
      requestInformation = $",";
    }

    // add request information, if we have a valid Http Context
    if (this.HttpContextAccessor?.HttpContext?.Connection != null)
    {   
      requestInformation += $",{this.HttpContextAccessor?.HttpContext?.Connection?.RemoteIpAddress},{this.HttpContextAccessor?.HttpContext?.Request?.GetDisplayUrl()}";
    }
    else
    {
      requestInformation += $",,";
    }

    if (!String.IsNullOrEmpty(this.HttpContextAccessor?.HttpContext?.Request.Headers["Referer"] ))
    {
      requestInformation += $",{this.HttpContextAccessor?.HttpContext?.Request.Headers["Referer"]}";
    }
    else
    {
      requestInformation += $",";
    }

    if (exception != null)
    {
      return $"C,{DateTime.UtcNow:O},{logLevel},{this.Category}{requestInformation},{formatter(state, exception)} {exception.Message}: {exception}".ReplaceLineEndings().Replace(Environment.NewLine, "|").Replace("\n", "");
    }
    else
    {
      return $"C,{DateTime.UtcNow:O},{logLevel},{this.Category}{requestInformation},{formatter(state, exception)}".ReplaceLineEndings().Replace(Environment.NewLine, "|");
    }
  }

  public bool IsEnabled(LogLevel logLevel)
  {
    return this.TextFileLoggerOptions.Value.Enabled;
  }

  public IDisposable BeginScope<TState>(TState state) => ScopeProvider?.Push(state);

  private void LogMessage(RunningTask task, string message)
  {
    string logPath = System.IO.Path.Combine(this.TextFileLoggerOptions.Value.Path, ScheduledTask.SCHEDULED_TASKS_LOG_SUBPATH, task.ScheduledTask.GetLogFolderName());
    string logFileName = $"{task.StartDate.ToString(LogFileConstants.DATETIME_FILENAME_FORMAT)}_{this.MachineOptions.Value.MachineName}.log";

    LogMessage(message, logPath, logFileName);
  }

  private void LogMessage(string message)
  {
    string fileName = $"{DateTime.UtcNow.ToString(LogFileConstants.DATE_FILENAME_FORMAT)}_{this.MachineOptions.Value.MachineName}.log";
    LogMessage(message, this.TextFileLoggerOptions.Value.Path, fileName);
  }

  private void LogMessage(string Message, string path, string fileName)
  {
    string logFilePath = Path.Combine(path, fileName);

    if (!System.IO.Directory.Exists(path))
    {
      System.IO.Directory.CreateDirectory(path);
    }

    try
    {
      File.AppendAllText(logFilePath, Message + Environment.NewLine);
    }
    catch (System.UnauthorizedAccessException)
    {
      // stop unauthorized access exception (for logs folder) from stopping the application from running.  Logging
      // providers other than the text file logger will often be enabled/available for troubleshooting, so the log
      // message can be viewed by other means.  Also this is a potentially common error during first-time install
      // which is reported by the installation wizard so we want Nucleus to be able to run so it can show the wizard.
      return;
    }
        
    // remove old log files: only do this once per day
    if (!LastExpiredLogsCheckDate.HasValue || LastExpiredLogsCheckDate.Value.Date < DateTime.UtcNow.Date)
    {
      LastExpiredLogsCheckDate = DateTime.UtcNow.Date;
      RemoveExpiredLogs(this.TextFileLoggerOptions.Value.Path);
    }    
  }

  private void RemoveExpiredLogs(string path)
  {
    foreach (string logFile in Directory.GetFiles(path, "*.log"))
    {
      // try to avoid deleting log files that don't belong to Nucleus by checking that the filename 
      // is in the expected format.
      Match match = LOG_FILE_REGEX().Match(logFile);

      if (match.Success)
      {
        try
        {
          FileInfo objFileData = new(logFile);

          if (objFileData.LastWriteTimeUtc < DateTime.UtcNow.Date.Add(-this.TextFileLoggerOptions.Value.LogFileExpiry))
          {
            objFileData.Delete();
          }
        }
        catch (Exception)
        {
          // suppress exception deleting old log file (as this operation is non-critical)
        }
      }
    }

    // check sub-folders.  Scheduled tasks (and theoretically other components) could write logs to sub-folders.
    foreach (string subFolder in Directory.GetDirectories(path))
    {
      RemoveExpiredLogs(subFolder);
    }
  }
}

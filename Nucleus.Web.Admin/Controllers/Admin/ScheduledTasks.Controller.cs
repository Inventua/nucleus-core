using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models.Configuration;
using Nucleus.Abstractions.Models.TaskScheduler;
using Nucleus.Extensions;
using Nucleus.Extensions.Excel;
using Nucleus.Extensions.Logging;

namespace Nucleus.Web.Controllers.Admin;

[Area("Admin")]
[Authorize(Policy = Nucleus.Abstractions.Authorization.Constants.SYSTEM_ADMIN_POLICY)]
public partial class ScheduledTasksController : Controller
{
  private IOptions<MachineOptions> MachineOptions { get; }
  private IScheduledTaskManager ScheduledTaskManager { get; }
  private RunningTaskQueue Queue { get; }
  private ILogger<ScheduledTasksController> Logger { get; }

  private string LogFolderPath { get; }

  [System.Text.RegularExpressions.GeneratedRegex(LogFileConstants.LOGFILE_REGEX)]
  private static partial System.Text.RegularExpressions.Regex LOG_FILE_REGEX();

  public ScheduledTasksController(ILogger<ScheduledTasksController> logger, IOptions<MachineOptions> machineOptions, IOptions<TextFileLoggerOptions> options, IScheduledTaskManager scheduledTaskManager, RunningTaskQueue queue)
  {
    this.ScheduledTaskManager = scheduledTaskManager;
    this.Queue = queue;
    this.LogFolderPath = System.IO.Path.Combine(options.Value.Path, ScheduledTask.SCHEDULED_TASKS_LOG_SUBPATH);
    this.MachineOptions = machineOptions;
    this.Logger = logger;
  }

  /// <summary>
  /// Display the tasks list
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Index()
  {
    return View("Index", await BuildViewModel());
  }

  /// <summary>
  /// Display the tasks list
  /// </summary>
  /// <returns></returns>
  [HttpPost]
  public async Task<ActionResult> List(ViewModels.Admin.ScheduledTaskIndex viewModel)
  {
    return View("_ScheduledTasksList", await BuildViewModel(viewModel));
  }

  /// <summary>
  /// Display the task editor
  /// </summary>
  /// <returns></returns>
  [HttpGet]
  public async Task<ActionResult> Editor(Guid id)
  {
    ViewModels.Admin.ScheduledTaskEditor viewModel;

    viewModel = await BuildViewModel(id == Guid.Empty ? await ScheduledTaskManager.CreateNew() : await ScheduledTaskManager.Get(id));

    return View("Editor", viewModel);
  }

  [HttpGet]
  public async Task<ActionResult> UpdateStatus(Guid id)
  {
    ViewModels.Admin.ScheduledTaskEditor viewModel = new();

    viewModel.ScheduledTask = await ScheduledTaskManager.Get(id);
    viewModel.LatestHistory = await this.ScheduledTaskManager.GetMostRecentHistory(viewModel.ScheduledTask, !viewModel.ScheduledTask.InstanceType.HasValue || viewModel.ScheduledTask.InstanceType == ScheduledTask.InstanceTypes.PerInstance ? null : this.MachineOptions.Value.MachineName);

    viewModel.Progress = new() { Status = ScheduledTaskProgress.State.None };
    if (id != Guid.Empty)
    {
      RunningTask queueItem = this.Queue.ToList()
        .Where(item => item.ScheduledTask.Id == id)
        .FirstOrDefault();

      if (queueItem != null)
      {
        viewModel.Progress = queueItem.Progress;
        viewModel.StartTime = queueItem.StartDate;
      }
      else
      {
        if (viewModel.LatestHistory?.FinishDate > DateTime.UtcNow.AddMinutes(-1))
        {
          viewModel.Progress = new() { Status = viewModel.LatestHistory.Status };
        }
      }
    }

    return View("_TaskStatus", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> AddScheduledTask()
  {
    return View("Editor", await BuildViewModel(new ScheduledTask()));
  }

  [HttpPost]
  public async Task<ActionResult> Save(ViewModels.Admin.ScheduledTaskEditor viewModel)
  {
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    await this.ScheduledTaskManager.Save(viewModel.ScheduledTask);

    return View("Index", await BuildViewModel());
  }

  [HttpPost]
  public async Task<ActionResult> RunNow(ViewModels.Admin.ScheduledTaskEditor viewModel)
  {
    if (!ControllerContext.ModelState.IsValid)
    {
      return BadRequest(ControllerContext.ModelState);
    }

    await this.ScheduledTaskManager.RunNow(viewModel.ScheduledTask);

    ScheduledTask original = viewModel.ScheduledTask;
    viewModel = await BuildViewModel(await ScheduledTaskManager.Get(viewModel.ScheduledTask.Id));
    viewModel.ScheduledTask = original;

    if (viewModel.Progress.Status == ScheduledTaskProgress.State.None)
    {
      viewModel.Progress = new()
      { 
       Status = ScheduledTaskProgress.State.Running
      };
    
      viewModel.StartTime= DateTime.UtcNow;
    }

    return View("Editor", viewModel);
  }

  [HttpPost]
  public async Task<ActionResult> DeleteScheduledTask(ViewModels.Admin.ScheduledTaskEditor viewModel)
  {
    await this.ScheduledTaskManager.Delete(viewModel.ScheduledTask);
    return View("Index", await BuildViewModel());
  }


  [HttpGet]
  public ActionResult DownloadLogFile(string logFile, string format)
  {
    if (String.IsNullOrEmpty(logFile))
    {
      return BadRequest();
    }
    else
    {
      List<ViewModels.Admin.SystemIndex.LogEntry> data = ReadLogFile(logFile);

      switch (format)
      {
        case "excel":
          var exporter = new ExcelWriter<ViewModels.Admin.SystemIndex.LogEntry>(ExcelWorksheet.Modes.AutoDetect, nameof(ViewModels.Admin.SystemIndex.LogEntry.IsValid));
          string worksheetName = System.IO.Path.GetFileNameWithoutExtension(logFile);
          exporter.Worksheet.Name = worksheetName.Substring(0, worksheetName.Length> 32 ? 32 : worksheetName.Length);
          exporter.Export(data);
          return File(exporter.GetOutputStream(), ExcelWorksheet.MIMETYPE_EXCEL, $"{exporter.Worksheet.Name}.xlsx");

        default:
          byte[] content = System.Text.Encoding.UTF8.GetBytes(String.Join("\r\n", data));
          return File(content, "text/plain", logFile);
      }
    }
  }


  private void ReadLogFile(Nucleus.Abstractions.Models.Paging.PagingSettings settings, ViewModels.Admin.ScheduledTaskEditor.LogSettingsViewModel viewModel)
  {
    List<ViewModels.Admin.SystemIndex.LogEntry> results = ReadLogFile(viewModel.LogFile);

    viewModel.LogContent = new(settings)
    {
      TotalCount = results.Count
    };

    viewModel.LogContent.Items = results
      .Where(logitem => logitem.IsMatch(viewModel))
      .Skip(viewModel.LogContent.FirstRowIndex)
      .Take(viewModel.LogContent.PageSize)
      .ToList();

    if (viewModel.LogSortDescending)
    {
      viewModel.LogContent.Items = viewModel.LogContent.Items.Reverse().ToList();
    }
  }

  private List<ViewModels.Admin.SystemIndex.LogEntry> ReadLogFile(string filename)
  {
    const int MAX_RETRIES = 10;

    List<ViewModels.Admin.SystemIndex.LogEntry> results = [];
    string[] logContent = null;

    if (!String.IsNullOrEmpty(filename))
    {
      string logFilePath = System.IO.Path.Combine(this.LogFolderPath, filename);

      if (System.IO.File.Exists(logFilePath))
      {
        int retry = 0;
        do
        {
          try
          {
            logContent = System.IO.File.ReadAllLines(logFilePath);
          }
          catch (Exception)
          {
            // suppress and retry            
            retry++;
            if (retry >= MAX_RETRIES) throw;
          }
        } while (logContent == null && retry < MAX_RETRIES);

        if (logContent != null)
        {
          foreach (string line in logContent)
          {
            results.Add(new ViewModels.Admin.SystemIndex.LogEntry(line));
          }
        }
        else
        {
          throw new InvalidOperationException($"Unable to read log file '{filename}'");
        }
      }
    }

    return results;
  }

  [HttpPost]
  public ActionResult GetLogFile(Guid id, ViewModels.Admin.ScheduledTaskEditor.LogSettingsViewModel viewModel)
  {
    ReadLogFile(viewModel.LogContent, viewModel);

    return View("../System/_Log", viewModel);
  }

  private System.IO.DirectoryInfo LogFolder(ScheduledTask scheduledTask)
  {
    return new(System.IO.Path.Combine(this.LogFolderPath, scheduledTask.GetLogFolderName()));
  }

  private async Task<ViewModels.Admin.ScheduledTaskIndex> BuildViewModel()
  {
    return await BuildViewModel(new ViewModels.Admin.ScheduledTaskIndex());
  }

  private async Task<ViewModels.Admin.ScheduledTaskIndex> BuildViewModel(ViewModels.Admin.ScheduledTaskIndex viewModel)
  {
    viewModel.ScheduledTasks = await this.ScheduledTaskManager.List(viewModel.ScheduledTasks);

    return viewModel;
  }

  private static string GetFriendlyName(System.Type type)
  {
    System.ComponentModel.DisplayNameAttribute displayNameAttribute = type.GetCustomAttributes(false)
      .Where(attr => attr is System.ComponentModel.DisplayNameAttribute)
      .Select(attr => attr as System.ComponentModel.DisplayNameAttribute)
      .FirstOrDefault();

    if (displayNameAttribute == null)
    {
      return $"{type.FullName}";
    }
    else
    {
      return displayNameAttribute.DisplayName;
    }
  }

  private async Task<ViewModels.Admin.ScheduledTaskEditor> BuildViewModel(ScheduledTask scheduledTask)
  {
    ViewModels.Admin.ScheduledTaskEditor viewModel = new();

    viewModel.ScheduledTask = scheduledTask;
    viewModel.AvailableServiceTypes =
      (await this.ScheduledTaskManager.ListBackgroundServices())
      .Select(type => new ViewModels.Admin.ScheduledTaskEditor.ServiceType(GetFriendlyName(type), $"{type.FullName},{type.Assembly.GetName().Name}"));

    viewModel.History = await this.ScheduledTaskManager.ListHistory(scheduledTask);
    viewModel.LatestHistory = await this.ScheduledTaskManager.GetMostRecentHistory(scheduledTask, !scheduledTask.InstanceType.HasValue || scheduledTask.InstanceType == ScheduledTask.InstanceTypes.PerInstance ? null : this.MachineOptions.Value.MachineName);

    viewModel.Progress = new() { Status = ScheduledTaskProgress.State.None };
    if (scheduledTask.Id != Guid.Empty)
    {
      RunningTask queueItem = this.Queue.ToList().Where(item => item.ScheduledTask.Id == scheduledTask.Id)
        .FirstOrDefault();

      if (queueItem != null)
      {
        viewModel.Progress = queueItem.Progress;
        viewModel.StartTime = queueItem.StartDate;
      }
    }

    if (scheduledTask.Id != Guid.Empty && !String.IsNullOrEmpty(this.LogFolderPath))
    {
      System.IO.DirectoryInfo logFolder = LogFolder(scheduledTask);
      if (logFolder.Exists)
      {
        List<Nucleus.Web.ViewModels.Admin.Shared.LogFileInfo> logs = [];
        foreach (System.IO.FileInfo file in logFolder.EnumerateFiles("*.log"))
        {
          System.Text.RegularExpressions.Match match = LOG_FILE_REGEX().Match(file.Name);

          if (match.Success && match.Groups.Count >= 3)
          {
            Logger.LogTrace("Log file {file.Name} matches the expected pattern.", file.Name);

            if (DateTime.TryParseExact(match.Groups[1].Value, LogFileConstants.DATETIME_FILENAME_FORMAT, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime logDate))
            {
              logs.Add(new Nucleus.Web.ViewModels.Admin.Shared.LogFileInfo()
              {
                Filename = System.IO.Path.Join(scheduledTask.GetLogFolderName(), file.Name),
                Title = $"{logDate.ToLocalTime():dd MMM yyyy HH:mm} [{match.Groups[2].Value}]",
                LogDate = logDate
              });
            }
            else
            {
              Logger.LogTrace("Could not parse the date for log file {file.Name}.", file.Name);
            }
          }
          else
          {
            Logger.LogTrace("Log file {file.Name} does not match the expected pattern.", file.Name);
          }
        }

        viewModel.LogSettings.LogFiles = logs.OrderByDescending(log => log.LogDate).ToList();
      }
    }

    if (!String.IsNullOrEmpty(viewModel.LogSettings.LogFile))
    {
      ReadLogFile(viewModel.LogSettings.LogContent, viewModel.LogSettings);
    }

    return viewModel;
  }
}

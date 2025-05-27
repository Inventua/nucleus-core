using System;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nucleus.Abstractions.Models.Configuration;

namespace Nucleus.Core.Logging;

/// <summary>
/// Creates an instance of the TextFileLogger.
/// </summary>
public class TextFileLoggingProvider : ILoggerProvider
{
  public IOptions<TextFileLoggerOptions> TextFileLoggerOptions { get; }
  public IOptions<MachineOptions> MachineOptions { get; }

  private IExternalScopeProvider ScopeProvider { get; }
  private IHttpContextAccessor HttpContextAccessor { get; }

  public TextFileLoggingProvider(IHttpContextAccessor accessor, IOptions<MachineOptions> machineOptions, IOptions<TextFileLoggerOptions> textFileLoggerOptions, IExternalScopeProvider scopeProvider)
  {
    this.HttpContextAccessor = accessor;
    this.TextFileLoggerOptions = textFileLoggerOptions;
    this.MachineOptions = machineOptions;
    this.ScopeProvider = scopeProvider;
  }

  public ILogger CreateLogger(string categoryName)
  {
    return new TextFileLogger(this.HttpContextAccessor, categoryName, this.TextFileLoggerOptions, this.MachineOptions, this.ScopeProvider);
  }

  public void Dispose()
  {
    GC.SuppressFinalize(this);
  }
}

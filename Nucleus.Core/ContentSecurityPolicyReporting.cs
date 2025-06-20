using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Office.PowerPoint.Y2021.M06.Main;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Nucleus.Core;

[ApiController]
public class ContentSecurityPolicyReporting  : ControllerBase
{
  private ILogger Logger { get; }

  public ContentSecurityPolicyReporting(ILogger<ContentSecurityPolicyReporting> logger)
  {
    this.Logger = logger;
  }

  ///// <summary>
  ///// Endpoint for receiving Content Security Policy reports.
  ///// </summary>
  ///// <returns></returns>
  //[HttpPost("_csp-reports")]
  //[IgnoreAntiforgeryToken]
  //public async Task<IActionResult> ReceiveCspReport()//CSPViolationReportBody report)
  //{
  //  // Log the CSP report 
  //  using (System.IO.StreamReader reader = new System.IO.StreamReader(Request.Body, Encoding.UTF8))
  //  {
  //    string report = await reader.ReadToEndAsync();
  //    Logger.LogWarning($"Content Security Policy Warning:\n{report}");
  //  }

  //  return NoContent();
  //}

  /// <summary>
  /// Endpoint for receiving Content Security Policy reports.
  /// </summary>
  /// <returns></returns>
  [HttpPost("_csp-reports")]
  [IgnoreAntiforgeryToken]  
  public IActionResult ReceiveCspReport(IEnumerable<CSPViolationReport> reports)
  {
    foreach(var report in reports)
    {
      // Set the source IP address of the report
      report.RemoteIpAddress = HttpContext.Connection.RemoteIpAddress ?? IPAddress.None;
      // Log the CSP report 
      Logger.LogWarning(report.ToString());
    }    
   
    return NoContent();
  }


  public class CSPViolationReport
  {
    /// <summary>
    /// The IP address of the client that sent the report. T
    /// </summary>
    [JsonIgnore]
    public IPAddress RemoteIpAddress { get;set; }

    /// <summary>
    /// Age of the report in seconds. Browsers may cache reports before sending them.
    /// </summary>
    [JsonPropertyName("age")]
    public int Age 
    {
      set 
      {
        this.ReportDateTime = DateTime.UtcNow.AddSeconds(-value);
      }
    }

    /// <summary>
    /// The date and time when the report was generated, calculated from the age property.
    /// </summary>
    [JsonIgnore]
    public DateTime ReportDateTime { get; private set; }

    /// <summary>
    /// The URL of the document where the violation occurred.
    /// </summary>
    [JsonPropertyName("url")]
    public string Url { get; set; }

    /// <summary>
    /// The type of the report, typically "csp-violation".
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; }

    /// <summary>
    /// The user agent string of the browser that generated the report.
    /// </summary>
    [JsonPropertyName("user_agent")]
    public string UserAgent { get; set; }

    /// <summary>
    /// The body of the report containing details about the CSP violation.
    /// </summary>
    [JsonPropertyName("body")]
    public CSPViolationReportBody Report { get; set; }

    public override string ToString()
    {
      return 
        $"A {this.Type} report was received from {this.RemoteIpAddress} at {this.ReportDateTime:O}\n{this.Report}\n\nUser-Agent: {this.UserAgent}";
    }
  }

  /// <summary>
  /// Represents the body of a Content Security Policy violation report.
  /// </summary>
  public class CSPViolationReportBody
  {
    /// <summary>
    /// The URL of the document where the violation occurred.
    /// </summary>
    [JsonPropertyName("documentURL")]
    public string DocumentUrl { get; set; }

    [JsonPropertyName("referrer")]
    public string Referrer { get; set; }

    [JsonPropertyName("blockedURL")]
    public string BlockedUrl { get; set; }

    [JsonPropertyName("effectiveDirective")]
    public string EffectiveDirective { get; set; }

    [JsonPropertyName("originalPolicy")]
    public string OriginalPolicy { get; set; }

    [JsonPropertyName("violatedDirective")]
    public string ViolatedDirective { get; set; }

    [JsonPropertyName("disposition")]
    public string Disposition { get; set; }

    [JsonPropertyName("status-code")]
    public int StatusCode { get; set; }

    [JsonPropertyName("sample")]
    public string ScriptSample { get; set; }

    [JsonPropertyName("lineNumber")]
    public int? LineNumber { get; set; }

    [JsonPropertyName("columnNumber")]
    public int? ColumnNumber { get; set; }

    [JsonPropertyName("sourceFile")]
    public string SourceFile { get; set; }

    public override string ToString()
    {
      return 
        $"The '{this.EffectiveDirective}' directive blocked {this.BlockedElement()} " +
        (this.LineNumber == null ? "" : $"(line #{this.LineNumber})") +
        $", url: '{this.DocumentUrl}'\n\n" + 
        $"The effective CSP policy was:\n{this.OriginalPolicy}";
    }

    private string BlockedElement()
    {
      if (this.BlockedUrl == "inline")
      { 
        return $"an inline {this.BlockedElementType()}"; 
      }
      else
      { 
        return this.BlockedElementType() + (!String.IsNullOrEmpty(this.BlockedUrl) ? $" '{this.BlockedUrl}'" : "");
      }
    }

    private string BlockedElementType()
    {
      switch (this.EffectiveDirective)
      {
        case "script-src":
        case "script-src-elem":
        case "script-src-attr":
          return "script";
        case "style-src":
        case "style-src-elem":
        case "style-src-attr":
          return "style";
        case "img-src":
          return "image";
        case "connect-src":
          return "connection";
        case "font-src":
          return "font";
        case "object-src":
          return "object";
        default:
          return this.EffectiveDirective;
      }
    }
  }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nucleus.Abstractions;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.FileSystem;
using Nucleus.Extensions;
using Nucleus.Extensions.IndexNow.Models;

namespace Nucleus.Extensions.IndexNow.Controllers;

[Extension("IndexNow")]
public class KeyController : Controller
{
  private Context Context { get; }
  private ILogger Logger { get; }

  public KeyController(Context Context, ILogger<KeyController> logger)
  {
    this.Context = Context;
    this.Logger = logger;
  }

  [HttpGet]
  [Route("indexnow-key-{id}.txt")]
  public ActionResult Index(string id)
  {
    Models.Settings settings = new();
    settings.GetSettings(this.Context.Site);

    if (settings.ApiKey == id)
    {
      this.Logger.LogDebug("Responding to IndexNow query for key '{id}'.", id);
      // IndexNow expects a "File" response.
      return File(System.Text.Encoding.UTF8.GetBytes(settings.ApiKey), "text/plain", $"indexnow-key-{id}.txt");
    }
    else
    {
      this.Logger.LogError("Bad IndexNow query for key '{id}' (does not match configured key).", id);
      return NotFound();
    }
  }
}
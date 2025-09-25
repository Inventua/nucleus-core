using System;

namespace Nucleus.Modules.DataViewer.Models;

/// <summary>
/// A HTTP header to be sent with HTTP requests.
/// </summary>
public class Header
{
  public Guid ModuleId { get; set; }

  public string Name { get; set; }

  public string Value { get; set; }

  public bool IsDeleted { get; set; } = false;
}

using System;
using Nucleus.Abstractions.Models;

#nullable enable

namespace Nucleus.Extensions.ChangeTracker.Models;

public class TrackedChange 
{
  public enum ChangeTypes
  {
    Create = 0,
    Update = 1,
    Delete = 2
  }

  public Guid Id { get; set; }

  public Guid SiteId { get; set; }
  public Page? Page { get; set; }
  public PageModule? Module { get; set; }

  public string? EntityType { get; set; }

  public string? EntityId { get; set; }

  public ChangeTypes ChangeType { get; set; }

  public string? Content { get; set; }
  
  public string? Delta { get; set; }

  public DateTime DateChanged { get; set; }

  public User? ChangedBy { get; set; }


}

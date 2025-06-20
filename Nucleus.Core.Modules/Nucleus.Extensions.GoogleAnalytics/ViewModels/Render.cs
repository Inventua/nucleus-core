using System;

namespace Nucleus.Extensions.GoogleAnalytics.ViewModels;

public class Render
{
  public string GoogleAnalyticsId { get; set; }
  public Boolean ExcludeAdministrators { get; set; } = true;

  public string Nonce { get; set; }
}

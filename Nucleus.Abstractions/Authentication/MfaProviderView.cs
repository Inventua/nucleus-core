using System;

namespace Nucleus.Abstractions.Authentication;

public abstract class MfaProviderView
{
  public string ViewName { get; set; } 

  public Guid ConfigurationId { get; set; }

  public string ConfigurationName { get; set; }

  public string ProviderTypeName { get; set; }

  public MfaProviderUserSettings ProviderUserSettings { get; set; }

  public string ProviderUserSettingsTypeName { get; set; }

  public string MfaProviderViewTypeName { get; set; }

  public Boolean Verified { get; set; }

  public string Message { get; set; }

  public string ChallengeResponse { get; set; }

}

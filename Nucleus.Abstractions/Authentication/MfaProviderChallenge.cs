using System;

namespace Nucleus.Abstractions.Authentication;

public abstract class MfaProviderChallenge : MfaProviderView
{

  public string ReturnUrl { get; set; } 

  public Guid SessionId { get; set; }


}

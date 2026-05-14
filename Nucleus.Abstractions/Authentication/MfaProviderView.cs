using System;

namespace Nucleus.Abstractions.Authentication;

/// <summary>
/// Class used to provide data to/from a multi-factor authentication (MFA) provider view used to edit or set up a MFA provider configuration for a user.
/// </summary>
public abstract class MfaProviderView
{
  /// <summary>
  /// Name/path of the view to render.
  /// </summary>
  public string ViewName { get; set; }

  /// <summary>
  /// This class (MfaProviderView) is always inherited and implemented by another class. The MfaProviderViewTypeName contains the short type name 
  /// (namespace.classname, assembly) of the class which implements MfaProviderView, and is used by our Model Binder Provider 
  /// (Nucleus.ViewFeatures.ModelBinding.InterfaceBinderProvider) to perform MVC deserialization into the correct class.
  /// </summary>
  public string MfaProviderViewTypeName { get; set; }

  /// <summary>
  /// Id of the MFA provider user configuration.
  /// </summary>
  public Guid ConfigurationId { get; set; }

  /// <summary>
  /// Friendly name of the configuration.
  /// </summary>
  public string ConfigurationName { get; set; }

  /// <summary>
  /// Short type name (namespace.class, assembly) for the MFA provider.
  /// </summary>
  public string ProviderTypeName { get; set; }

  /// <summary>
  /// Gets or sets the provider-specific settings for the user's multi-factor authentication provider configuration.
  /// </summary>
  /// <remarks>
  /// This property contains the provider-specific "decoded" representation of a user's MFA configuration, which is stored/retrieved 
  /// from the database using the <see cref="Models.UserMfaProviderConfiguration"/> class.
  /// </remarks>
  public MfaProviderUserSettings ProviderUserSettings { get; set; }

  /// <summary>
  /// The ProviderUserSettings property always contains an instance of a class which inherits and implements MfaProviderUserSettings. The 
  /// ProviderUserSettingsTypeName property contains the short type name (namespace.classname, assembly) of the class which implements 
  /// MfaProviderUserSettings, and is used by our Model Binder Provider (Nucleus.ViewFeatures.ModelBinding.InterfaceBinderProvider) to 
  /// perform MVC deserialization into the correct class.
  /// </summary>
  public string ProviderUserSettingsTypeName { get; set; }

  /// <summary>
  /// Gets or sets whether the user has completed the verification process for this configuration.
  /// </summary>
  public Boolean Verified { get; set; }

  /// <summary>
  /// Error or warning message.
  /// </summary>
  public string Message { get; set; }

  /// <summary>
  /// The value entered by the user in response to a challenge, used to verify that the user has successfully set up the congfiguration.
  /// </summary>
  public string ChallengeResponse { get; set; }
}

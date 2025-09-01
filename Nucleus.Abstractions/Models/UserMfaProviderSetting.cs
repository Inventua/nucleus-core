
namespace Nucleus.Abstractions.Models;

/// <summary>
/// Represents a user's multifactor authentication (MFA) setting.
/// </summary>
public class UserMfaProviderSetting : ModelBase
{
  /// <summary>
  /// Setting name (key).
  /// </summary>
  public string SettingName { get; set; }

  /// <summary>
  /// Setting value.
  /// </summary>
  public string SettingValue { get; set; }
}

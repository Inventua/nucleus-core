using System;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;

namespace Nucleus.Abstractions.Mail;

/// <summary>
/// Base implementation of <see cref="ISmsClient"/> which includes an implementation of the <see cref="Site"/> property, and shared methods used to create emails.
/// </summary>
public abstract class SmsClientBase : ISmsClient
{
  /// <summary>
  /// Specifies the <seealso cref="Site"/> that is using this instance.
  /// </summary>
  public Site Site { get; set; }

  /// <summary>
  /// Generate a fully qualified path to the settings (cshtml) partial view for the mail client.
  /// </summary>
  /// <remarks>
  /// Return null or an empty string if there is no settings view for the mail client.
  /// </remarks>
  /// <returns></returns>
  public abstract string SettingsPath { get; }

  /// <summary>
  /// Return the extended settings type for the mail client.
  /// </summary>
  /// <remarks>
  /// Returns null if there is no settings view for the mail client.
  /// </remarks>
  public abstract ISmsSettings GetSettings(Site site);

  /// <summary>
  /// Save the settings for the mail client.
  /// </summary>
  public abstract void SetSettings(Site site, ISmsSettings settings);
    
  /// <summary>
  /// Dispose of resources.
  /// </summary>
  public virtual void Dispose() { }

  /// <summary>
  /// Parse the specified template, and send the resulting SMS to the specified to address.
  /// </summary>
  /// <param name="template"></param>
  /// <param name="model"></param>
  /// <param name="to"></param>
  /// <typeparam name="TModel"></typeparam>
  public abstract Task Send<TModel>(MailTemplate template, TModel model, string to)  where TModel : class;

}

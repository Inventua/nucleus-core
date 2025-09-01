using System;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;

namespace Nucleus.Abstractions.Mail;

/// <summary>
/// Base interface for the <see cref="IMailClient"/> interface."/>
/// </summary>
public interface ICommunicationsClient<T> : IDisposable
  where T : ICommunicationsClientSettings
{
  /// <summary>
  /// Specifies the <seealso cref="Site"/> that is using this instance.
  /// </summary>
  public Site Site { get; set; }

  /// <summary>
  /// Generate a fully qualified path to the settings (cshtml) partial view for the communications client.
  /// </summary>
  /// <remarks>
  /// Return null or an empty string if there is no settings view for the communications client.
  /// </remarks>
  public abstract string SettingsPath { get; }

  /// <summary>
  /// Return the extended settings type for the communications client.
  /// </summary>
  /// <remarks>
  /// Return null if there is no settings view for the communications client.
  /// </remarks>
  public abstract T GetSettings(Site site);

  /// <summary>
  /// Return the settings type for the communications client.
  /// </summary>
  /// <remarks>
  /// Return null if there is no settings view for the communications client.
  /// </remarks>
  public abstract void SetSettings(Site site, T settings);

  /// <summary>
  /// Parse the specified template, and send the resulting email to the specified to address.
  /// </summary>
  /// <param name="template"></param>
  /// <param name="model"></param>
  /// <param name="to"></param>
  /// <typeparam name="TModel"></typeparam>
  public Task Send<TModel>(MailTemplate template, TModel model, string to)
      where TModel : class;
}

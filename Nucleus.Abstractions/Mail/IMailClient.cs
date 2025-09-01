using System;
using System.Threading.Tasks;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;

namespace Nucleus.Abstractions.Mail;

/// <summary>
/// Allows Nucleus core and extensions to sent email using a configured email provider.
/// </summary>
/// <remarks>
/// Use <see cref="IMailClientFactory.Create(Site)"/> to create an instance of this class.
/// </remarks>
public interface IMailClient : ICommunicationsClient<IMailSettings>
{
  /// <summary>
  /// Parse the specified template, and send the resulting email to the specified to address.
  /// </summary>
  /// <param name="template"></param>
  /// <param name="model"></param>
  /// <param name="to"></param>
  /// <typeparam name="TModel"></typeparam>
  /// <remarks>
  /// The send method needs to be defined directly here (in IMailClient) even though it is already defined
  /// in <see cref="ICommunicationsClient{T}" /> to maintain backward compatibility with extensions which were compiled 
  /// with references to versions before ICommunicationsClient was created.
  /// </remarks>
  public new Task Send<TModel>(MailTemplate template, TModel model, string to)
      where TModel : class;
}

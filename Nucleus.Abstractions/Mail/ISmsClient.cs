using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Abstractions.Mail;

/// <summary>
/// Allows Nucleus core and extensions to sent SMS text messages using a configured provider.
/// </summary>
/// <remarks>
/// Use <see cref="ISmsClientFactory"/> to create an instance of this class.
/// </remarks>
public interface ISmsClient : ICommunicationsClient<ISmsSettings>
{
}

using System.Linq;
using System.Security.Cryptography.X509Certificates;

namespace Nucleus.Packaging;

/// <summary>
/// Represents an exception that occurs during certificate validation.
/// </summary>
public class CertificateException : System.Security.Cryptography.CryptographicException
{
  /// <summary>
  /// Gets the chain status associated with the certificate validation failure.
  /// </summary>
  public X509ChainStatus[] ChainStatus { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="CertificateException"/> class with a specified error message and chain status.
  /// </summary>
  /// <param name="message"></param>
  /// <param name="chainStatus"></param>
  public CertificateException(string message, X509ChainStatus[] chainStatus) : base(message + " " + SerializeChainStatus(chainStatus))
  {
    ChainStatus = chainStatus;
  }

  private static string SerializeChainStatus(X509ChainStatus[] chainStatus)
  {
    return string.Join(", ", chainStatus.Select(status => $"{status.Status}: {status.StatusInformation}"));
  }
}

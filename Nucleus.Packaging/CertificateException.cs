using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Nucleus.Packaging;

public class CertificateException : System.Security.Cryptography.CryptographicException
{
  public X509ChainStatus[] ChainStatus { get; }

  public CertificateException(string message, X509ChainStatus[] chainStatus) : base(message)
  {
    ChainStatus = chainStatus;
  }

}

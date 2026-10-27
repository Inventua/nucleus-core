using System.Security.Cryptography.X509Certificates;

namespace Nucleus.Packaging.Test;

internal class Program
{
  static void Main(string[] args)
  {
    // the args are the certificate identifier and the path to the package (zip) to sign
    string certificateIdentity = args[0];
    string packagePath = args[1];

    Console.WriteLine($"Signing package '{packagePath}' with certificate identifier '{certificateIdentity}'...");

    X509Store x509Store = new(StoreName.My, StoreLocation.CurrentUser);
    x509Store.Open(OpenFlags.OpenExistingOnly);

    X509Certificate2Collection x509Certificate2Collection = x509Store.Certificates.Find(X509FindType.FindBySerialNumber, certificateIdentity, validOnly: false);

    Signing.Sign(packagePath, "package.xml", certificateIdentity, false);
  }
}

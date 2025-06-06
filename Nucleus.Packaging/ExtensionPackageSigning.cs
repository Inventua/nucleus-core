using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml;

namespace Nucleus.Packaging.Signing
{
  /// <summary>
  /// Class to sign a Nucleus extension package (zip file) by adding a signature to the package.xml file.
  /// </summary>
  /// <remarks>
  /// The signature format is similar to an XML Digital Signature, but it is not a full XMLDSig implementation. We do not
  /// canonicalize or transform the package.xml file, and we include the other files in the zip archive in the signature 
  /// calculation, not just the XML file.
  /// </remarks>
  public class ExtensionPackageSigning
  {
    public static readonly HashAlgorithmName SIGNATURE_ALGORITHM = HashAlgorithmName.SHA256;
    public static readonly RSASignaturePadding SIGNATURE_PADDING = RSASignaturePadding.Pkcs1;

    public const string SIGNATURE_ENCODING = "base64";


    private struct XmlPaths
    {
      public const string NamespacePrefix = "package-ns";

      public struct Paths
      {
        public const string Package = "/" + NamespacePrefix + ":" + Elements.PackageElement;
        public const string PackageSignature = Package + "/" + NamespacePrefix + ":" + Elements.SignatureElement;
        public const string SignatureValue = PackageSignature + "/" + NamespacePrefix + ":" + Elements.SignatureValueElement;
        public const string SigningCertificate = PackageSignature + "/" + NamespacePrefix + ":" + Elements.SigningCertificateElement;
        public const string ChainCertificates = PackageSignature + "/" + NamespacePrefix + ":" + Elements.CertificateChainElement + "/" + NamespacePrefix + ":" + Elements.CertificateChainCertificateElement;

      }

      public struct Elements
      {
        public const string PackageElement = "package";
        public const string SignatureElement = "signature";
        public const string SignatureValueElement = "signatureValue";
        public const string SigningCertificateElement = "signingCertificate";
        public const string CertificateChainElement = "certificateChain";
        public const string CertificateChainCertificateElement = "chainCertificate";
      }
    }

    /// <summary>
    /// Signs the specified zip file by adding a signature to the package manifest file (package.xml) using the specified certificate identity
    /// (thumbprint, serial number, subject key identifier or subject name).
    /// </summary>
    /// <param name="zipFile"></param>
    /// <param name="packageManifestFilename"></param>
    /// <param name="certificateIdentity"></param>
    /// <param name="allowInvalidCertificates">
    /// Allows invalid certificates to be used for package signing. This option is for use in testing scenarios only and should not 
    /// be used in production.
    /// </param>
    /// <exception cref="ArgumentException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public static void Sign(string zipFile, string packageManifestFilename, string certificateIdentity, Boolean allowInvalidCertificates)
    {
      if (string.IsNullOrEmpty(zipFile))
      {
        throw new ArgumentException("Zip file path cannot be null or empty.", nameof(zipFile));
      }

      if (string.IsNullOrEmpty(packageManifestFilename))
      {
        throw new ArgumentException("Package manifest filename cannot be null or empty.", nameof(packageManifestFilename));
      }

      if (string.IsNullOrEmpty(certificateIdentity))
      {
        throw new ArgumentException("Certificate identity cannot be null or empty.", nameof(certificateIdentity));
      }

      X509Certificate2 certificate = LoadCertificate(certificateIdentity.Replace(" ", "").Trim(), allowInvalidCertificates);

      // generate the signature
      using (FileStream zipFileStream = new FileStream(zipFile, FileMode.Open, FileAccess.ReadWrite))
      {
        using (ZipArchive archive = new ZipArchive(zipFileStream, ZipArchiveMode.Update))
        {
          byte[] signature = GenerateSignature(archive, packageManifestFilename, certificate);

          // write the signature to package.xml (in the zip archive)
          WriteSignature(archive, packageManifestFilename, certificate, signature);
        }
      }

      // validate the signature
      using (FileStream zipFileStream = new FileStream(zipFile, FileMode.Open, FileAccess.ReadWrite))
      {
        using (ZipArchive archive = new ZipArchive(zipFileStream, ZipArchiveMode.Update))
        {
          if (!ValidateSignature(archive, packageManifestFilename))
          {
            throw new InvalidOperationException("Signature validation failed for the package manifest file: " + packageManifestFilename);
          }
        }
      }

      // validate the certificate chain
      if (!allowInvalidCertificates)
      {
        using (FileStream zipFileStream = new FileStream(zipFile, FileMode.Open, FileAccess.ReadWrite))
        {

          using (ZipArchive archive = new ZipArchive(zipFileStream, ZipArchiveMode.Update))
          {
            if (!ValidateCertificateChain(archive, packageManifestFilename))
            {
              throw new InvalidOperationException("Certificate validation failed for the package manifest file: " + packageManifestFilename);
            }
          }
        }
      }
    }

    /// <summary>
    /// Loads the certificate from the current user's certificate store based on the specified identity, which can be the certificate
    /// thumbprint, serial number, subject key identifier or subject name.
    /// </summary>
    /// <param name="certificateIdentity"></param>
    /// <param name="allowInvalidCertificate"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    /// <exception cref="ApplicationException"></exception>
    private static X509Certificate2 LoadCertificate(string certificateIdentity, Boolean allowInvalidCertificate)
    {
      X509Certificate2 certificate = FindCertificate(certificateIdentity, allowInvalidCertificate);

      // if the certificate is found and is valid, return it
      if (certificate != null)
      {
        if (!allowInvalidCertificate)
        {
          // check that the certificate has a private key          
          if (!certificate.HasPrivateKey)
          {
            throw new InvalidOperationException("The selected certificate does not have a private key: identity [" + certificateIdentity + "].");
          }

          // check that the certificate is for code signing
          if
          (
            !certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()            
              .Any(ext => ext.EnhancedKeyUsages.OfType<Oid>().Any(oid=> oid.Value == "1.3.6.1.5.5.7.3.3"))  // 1.3.6.1.5.5.7.3.3 = Code Signing
          )
          {
            throw new InvalidOperationException("The selected certificate is not a code signing certificate: identity [" + certificateIdentity + "].");
          }
        }
      }
      else
      {
        throw new ApplicationException("Invalid certificate identity [" + certificateIdentity + "].");
      }

      return certificate;
    }

    /// <summary>
    /// Finds a certificate in the current user's certificate store based on the specified identity, which can be the certificate 
    /// thumbprint, serial number, subject key identifier or subject name.
    /// </summary>
    /// <param name="certificateIdentity"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    private static X509Certificate2 FindCertificate(string certificateIdentity, Boolean allowInvalidCertificate)
    {
      List<X509Certificate2> certificates = new List<X509Certificate2>();

      X509Store certificateStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
      certificateStore.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

      // find the certificate

      foreach (X509FindType searchType in new[] { X509FindType.FindByThumbprint, X509FindType.FindBySerialNumber, X509FindType.FindBySubjectKeyIdentifier, X509FindType.FindBySubjectName })
      {
        X509Certificate2Collection foundCertificates = certificateStore.Certificates.Find(searchType, certificateIdentity, false);
        if (foundCertificates.Count > 0)
        {
          certificates.AddRange(foundCertificates.OfType<X509Certificate2>());
          break;
        }
      }

      certificateStore.Close();

      if (certificates.Count == 1)
      {
        X509Chain chain = new X509Chain(false)
        {
          ChainPolicy = new X509ChainPolicy()
          {
            RevocationMode = X509RevocationMode.Online,
            VerificationTime = DateTime.Now,
            VerificationFlags = X509VerificationFlags.NoFlag
          }
        };

        if (!allowInvalidCertificate && !chain.Build(certificates.First()))
        {
          throw new InvalidOperationException($"Certificate is not valid: identity [{certificateIdentity}]. {String.Join(" ", chain.ChainStatus.Select(status => $"{status.Status}: {status.StatusInformation}"))}");
        }

        return certificates.First();
      }
      else if (certificates.Count == 0)
      {
        throw new InvalidOperationException("The specified certificate was not found [" + certificateIdentity + "].");
      }
      else
      {
        // This should never happen
        throw new InvalidOperationException("Multiple certificates found with same identity [" + certificateIdentity + "].");
      }
    }

    /// <summary>
    /// Generates a signature for the package manifest file in the zip archive using the specified certificate.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <param name="certificate"></param>
    /// <returns></returns>
    private static byte[] GenerateSignature(ZipArchive archive, string packageManifestFilename, X509Certificate2 certificate)
    {
      // calculate the hash of the files inside the ZIP file, with special handling for package.xml (ignore the signature section)
      MemoryStream input = BuildPayload(archive, packageManifestFilename);

      using (HashAlgorithm hashAlgorithm = CreateHashAlgorithm(SIGNATURE_ALGORITHM))
      {
        // calculate the hash
        byte[] hash = hashAlgorithm.ComputeHash(input);

        // this is a deliberate use of "var" to avoid a "System.InvalidCastException: '[A]System.Security.Cryptography.RSACng cannot be cast
        // to [B]System.Security.Cryptography.RSACng. Type A originates from 'System.Core, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
        // in the context 'Default' at location 'C:\WINDOWS\Microsoft.Net\assembly\GAC_MSIL\System.Core\v4.0_4.0.0.0__b77a5c561934e089\System.Core.dll'. Type
        // B originates from 'System.Security.Cryptography.Cng, Version=4.3.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' in the context 'LoadFrom' at
        // location 'C:\Development\Inventua\Nucleus\Developer Tools\Nucleus.DeveloperTools.MSBuild\bin\Debug\netstandard2.0\System.Security.Cryptography.Cng.dll'.'
        using (var rsa = certificate.GetRSAPrivateKey())
        {
          // sign the hash with the private key
          return rsa.SignHash(hash, SIGNATURE_ALGORITHM, SIGNATURE_PADDING);
        }
      }
    }

    public static Boolean HasSignature(ZipArchive archive, string packageManifestFilename)
    {
      if (archive == null)
      {
        throw new ArgumentNullException(nameof(archive), "Zip archive cannot be null.");
      }
      if (string.IsNullOrEmpty(packageManifestFilename))
      {
        throw new ArgumentException("Package manifest filename cannot be null or empty.", nameof(packageManifestFilename));
      }
      // check if the package.xml file contains a signature element
      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();
      if (entry == null)
      {
        return false; // package manifest file not found
      }
      using (Stream entryStream = entry.Open())
      {
        XmlDocument xmlDoc = ReadPackageXml(entryStream);
        XmlNode signatureNode = xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc));
        return signatureNode != null;
      }
    }

    /// <summary>
    /// Validates the signature of the package manifest file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    public static Boolean ValidateSignature(ZipArchive archive, string packageManifestFilename)
    {
      byte[] signature = ReadSignature(archive, packageManifestFilename);

      X509Certificate2 certificate = ReadCertificate(archive, packageManifestFilename);

      Stream input = BuildPayload(archive, packageManifestFilename);

      using (HashAlgorithm hashAlgorithm = CreateHashAlgorithm(SIGNATURE_ALGORITHM))
      {
        // calculate the hash
        byte[] hash = hashAlgorithm.ComputeHash(input);

        // this is a deliberate use of "var" to avoid a "System.InvalidCastException: '[A]System.Security.Cryptography.RSACng cannot be cast
        // to [B]System.Security.Cryptography.RSACng. Type A originates from 'System.Core, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
        // in the context 'Default' at location 'C:\WINDOWS\Microsoft.Net\assembly\GAC_MSIL\System.Core\v4.0_4.0.0.0__b77a5c561934e089\System.Core.dll'. Type
        // B originates from 'System.Security.Cryptography.Cng, Version=4.3.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' in the context 'LoadFrom' at
        // location 'C:\Development\Inventua\Nucleus\Developer Tools\Nucleus.DeveloperTools.MSBuild\bin\Debug\netstandard2.0\System.Security.Cryptography.Cng.dll'.'
        using (var rsa = certificate.GetRSAPublicKey())
        {
          return rsa.VerifyHash(hash, signature, SIGNATURE_ALGORITHM, SIGNATURE_PADDING);
        }
      }
    }

    /// <summary>
    /// Builds the payload for signing by reading the contents of the zip archive and removing the signature element from the package.xml file.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    private static MemoryStream BuildPayload(ZipArchive archive, string packageManifestFilename)
    {
      MemoryStream payload = new MemoryStream();

      foreach (ZipArchiveEntry entry in archive.Entries.OrderBy(zipEntry => zipEntry.Name, StringComparer.OrdinalIgnoreCase))
      {
        using (Stream entryStream = entry.Open())
        {
          if (entry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
          {
            // Read the package.xml file 
            // Note: we don't need to canonicalize or transform the XML because we are not transmitting it over the wire, we are storing
            // it in the zip file.
            XmlDocument xmlDoc = ReadPackageXml(entryStream);

            // remove the signature element
            xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc))
              ?.ParentNode
              ?.RemoveChild(xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc)));

            // add the remaining XML to the input stream
            xmlDoc.Save(payload);
          }
          else
          {
            entryStream.CopyTo(payload);
          }
        }
      }

      return payload;
    }

    /// <summary>
    /// Reads the signature from the package.xml file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    private static byte[] ReadSignature(ZipArchive archive, string packageManifestFilename)
    {
      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();

      if (entry == null)
      {
        throw new FileNotFoundException("Package manifest file not found in the zip archive.", packageManifestFilename);
      }

      using (Stream entryStream = entry.Open())
      {
        XmlDocument xmlDoc = ReadPackageXml(entryStream);
        XmlNode signatureNode = xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc));
        if (signatureNode == null)
        {
          throw new InvalidOperationException("Signature element not found in the package.xml file.");
        }
        XmlNode signatureValueNode = signatureNode.SelectSingleNode(XmlPaths.Paths.SignatureValue, BuildNamespaceManager(xmlDoc));
        if (signatureValueNode == null)
        {
          throw new InvalidOperationException("Signature value element not found in the signature element.");
        }
        return Convert.FromBase64String(signatureValueNode.InnerText);
      }
    }

    public static Boolean ValidateCertificateChain(ZipArchive archive, string packageManifestFilename)
    {
      X509Certificate2 signatureCertificate = ReadCertificate(archive, packageManifestFilename);
      IEnumerable<X509Certificate2> chainCertificates = ReadCertificateChain(archive, packageManifestFilename);
      DateTime signatureDate = ReadSignatureDate(archive, packageManifestFilename);

      //foreach (X509Certificate2 certificate in certificates)
      //{
        X509Chain chain = new X509Chain(false)
        {
          ChainPolicy = new X509ChainPolicy()
          {
            RevocationFlag = X509RevocationFlag.EntireChain,
            RevocationMode = X509RevocationMode.Online,
            VerificationTime = signatureDate,
            
            UrlRetrievalTimeout = TimeSpan.FromSeconds(30), 

            // Allow verification to succeed when the system does not have internet access
            VerificationFlags = 
              X509VerificationFlags.IgnoreRootRevocationUnknown | 
              X509VerificationFlags.IgnoreCtlSignerRevocationUnknown | 
              X509VerificationFlags.IgnoreCertificateAuthorityRevocationUnknown |
              X509VerificationFlags.IgnoreEndRevocationUnknown
          }
        };
        chain.ChainPolicy.ExtraStore.AddRange(chainCertificates.ToArray());

        if (!chain.Build(signatureCertificate))
        {
          throw new CertificateException($"Certificate chain is invalid", chain.ChainStatus);
        }

        //if (!certificate.Verify())
        //{
        //  throw new InvalidOperationException("Certificate chain validation failed for the certificate: " + certificate.Subject);
        //}
     // }

      return true;
    }

    /// <summary>
    /// Reads the signature chain from the package.xml file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    private static IEnumerable<X509Certificate2> ReadCertificateChain(ZipArchive archive, string packageManifestFilename)
    {
      List<X509Certificate2> results = new List<X509Certificate2>();

      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();

      if (entry == null)
      {
        throw new FileNotFoundException("Package manifest file not found in the zip archive.", packageManifestFilename);
      }

      using (Stream entryStream = entry.Open())
      {
        XmlDocument xmlDoc = ReadPackageXml(entryStream);
        XmlNode certificateNode = xmlDoc.SelectSingleNode(XmlPaths.Paths.SigningCertificate, BuildNamespaceManager(xmlDoc));
        if (certificateNode == null)
        {
          throw new InvalidOperationException($"{XmlPaths.Paths.SigningCertificate} element not found in the package.xml file.");
        }

        results.Add(new X509Certificate2(Convert.FromBase64String(certificateNode.InnerText)));

        foreach (XmlNode chainCertificate in xmlDoc.SelectNodes(XmlPaths.Paths.ChainCertificates, BuildNamespaceManager(xmlDoc)))
        {
          results.Add(new X509Certificate2(Convert.FromBase64String(chainCertificate.InnerText)));
        }
      }

      return results;
    }

    /// <summary>
    /// Reads the signature date from the package.xml file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    private static DateTime ReadSignatureDate(ZipArchive archive, string packageManifestFilename)
    {
      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();

      if (entry == null)
      {
        throw new FileNotFoundException("Package manifest file not found in the zip archive.", packageManifestFilename);
      }

      using (Stream entryStream = entry.Open())
      {
        XmlDocument xmlDoc = ReadPackageXml(entryStream);
        XmlElement signatureNode = (XmlElement)xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc));
        if (signatureNode == null)
        {
          throw new InvalidOperationException($"{XmlPaths.Paths.SignatureValue} element not found in the package.xml file.");
        }

        return XmlConvert.ToDateTime(signatureNode.GetAttribute("date"), XmlDateTimeSerializationMode.Utc);
      }
    }

    /// <summary>
    /// Reads the certificate from the package.xml file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException"></exception>
    /// <exception cref="InvalidOperationException"></exception>
    public static X509Certificate2 ReadCertificate(ZipArchive archive, string packageManifestFilename)
    {
      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();

      if (entry == null)
      {
        throw new FileNotFoundException("Package manifest file not found in the zip archive.", packageManifestFilename);
      }

      using (Stream entryStream = entry.Open())
      {
        XmlDocument xmlDoc = ReadPackageXml(entryStream);
        XmlNode certificateNode = xmlDoc.SelectSingleNode(XmlPaths.Paths.SigningCertificate, BuildNamespaceManager(xmlDoc));
        if (certificateNode == null)
        {
          throw new InvalidOperationException($"{XmlPaths.Paths.SigningCertificate} element not found in the package.xml file.");
        }

        return new X509Certificate2(Convert.FromBase64String(certificateNode.InnerText));
      }
    }

    /// <summary>
    /// Gets the publisher from the subject name of the certificate used to sign the package manifest file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <returns></returns>
    public static string GetPublisher(ZipArchive archive, string packageManifestFilename)
    {
      X509Certificate2 certificate = ReadCertificate(archive, packageManifestFilename);
      return certificate.GetNameInfo(X509NameType.SimpleName, false);
    }

    /// <summary>
    /// Reads the package.xml file from the zip archive and returns it as an XmlDocument.
    /// </summary>
    /// <param name="input"></param>
    /// <returns></returns>
    private static XmlDocument ReadPackageXml(Stream input)
    {
      XmlDocument xmlDoc = new System.Xml.XmlDocument();
      xmlDoc.PreserveWhitespace = true;

      xmlDoc.Load(input);

      return xmlDoc;
    }

    /// <summary>
    /// Writes the signature to the package.xml file in the zip archive.
    /// </summary>
    /// <param name="archive"></param>
    /// <param name="packageManifestFilename"></param>
    /// <param name="certificate"></param>
    /// <param name="signature"></param>
    private static void WriteSignature(ZipArchive archive, string packageManifestFilename, X509Certificate2 certificate, byte[] signature)
    {
      ZipArchiveEntry entry = archive.Entries
        .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        .FirstOrDefault();

      using (Stream entryStream = entry.Open())
      {
        // Read the package.xml file 
        XmlDocument xmlDoc = ReadPackageXml(entryStream);

        // if a signature element already exists, remove it
        xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc))
          ?.ParentNode
          ?.RemoveChild(xmlDoc.SelectSingleNode(XmlPaths.Paths.PackageSignature, BuildNamespaceManager(xmlDoc)));

        // create the signature element
        XmlElement signatureElement = xmlDoc.CreateElement(XmlPaths.Elements.SignatureElement, xmlDoc.DocumentElement.NamespaceURI);

        signatureElement.SetAttribute("algorithm", SIGNATURE_ALGORITHM.ToString());
        signatureElement.SetAttribute("padding", SIGNATURE_PADDING.ToString());
        signatureElement.SetAttribute("encoding", SIGNATURE_ENCODING);
        signatureElement.SetAttribute("date", XmlConvert.ToString(DateTime.UtcNow, XmlDateTimeSerializationMode.Utc));

        // create and add the signature value element to the signature element
        XmlElement signatureValueElement = xmlDoc.CreateElement(XmlPaths.Elements.SignatureValueElement, xmlDoc.DocumentElement.NamespaceURI);
        signatureValueElement.InnerText = Convert.ToBase64String(signature);

        signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n    "));
        signatureElement.AppendChild(signatureValueElement);

        // create and add the certificate element to the signature element
        XmlElement signingCertificateElement = xmlDoc.CreateElement(XmlPaths.Elements.SigningCertificateElement, xmlDoc.DocumentElement.NamespaceURI);
        // Export(X509ContentType.Cert) exports public information only (not the private key)
        signingCertificateElement.InnerText = Convert.ToBase64String(certificate.Export(X509ContentType.Cert));

        signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n    "));
        signatureElement.AppendChild(signingCertificateElement);

        // create and add the certificate element to the signature element
        XmlElement certificateChainElement = xmlDoc.CreateElement(XmlPaths.Elements.CertificateChainElement, xmlDoc.DocumentElement.NamespaceURI);
        X509Chain chain = new X509Chain();

        if (chain.Build(certificate))
        {
          if (chain.ChainElements.Count >= 2) // at least the certificate itself and one CA certificate
          {
            foreach (X509ChainElement chainElement in chain.ChainElements)
            {
              if (!chainElement.Certificate.Equals(certificate))  // skip the certificate itself
              {
                XmlElement caChainElement = xmlDoc.CreateElement(XmlPaths.Elements.CertificateChainCertificateElement, xmlDoc.DocumentElement.NamespaceURI);
                caChainElement.InnerText = Convert.ToBase64String(chainElement.Certificate.Export(X509ContentType.Cert));

                certificateChainElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n      "));
                certificateChainElement.AppendChild(caChainElement);
              }
            }
          }
          else
          {
            // No certificate authority chain found
            throw new InvalidOperationException("No certificate authority found for the certificate used to sign the package manifest file.");
          }
        }
        else
        {
          // No certificate authority found
          throw new InvalidOperationException(String.Join(" ", chain.ChainStatus.Select(status => $"{status.Status}: {status.StatusInformation}")));
        }

        // add the certificate authority element to the signature element
        signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n    "));
        signatureElement.AppendChild(certificateChainElement);
        signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n"));

        // add the signature element to the package
        XmlNode packageElement = xmlDoc.SelectSingleNode(XmlPaths.Paths.Package, BuildNamespaceManager(xmlDoc));

        packageElement.AppendChild(xmlDoc.CreateSignificantWhitespace("  "));
        packageElement.AppendChild(signatureElement);
        packageElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n"));

        // write the edited xml document to the zip archive
        entryStream.Position = 0; // Reset the entry stream position
        xmlDoc.Save(entryStream);
      }
    }

    /// <summary>
    /// Creates a hash algorithm instance based on the specified algorithm name.
    /// </summary>
    /// <param name="algorithmName"></param>
    /// <returns></returns>
    /// <exception cref="NotSupportedException"></exception>
    private static HashAlgorithm CreateHashAlgorithm(HashAlgorithmName algorithmName)
    {
      if (algorithmName == HashAlgorithmName.SHA256)
      {
        return SHA256Managed.Create();
      }
      else if (algorithmName == HashAlgorithmName.SHA384)
      {
        return SHA384Managed.Create();
      }
      else if (algorithmName == HashAlgorithmName.SHA512)
      {
        return SHA512Managed.Create();
      }
      else
      {
        throw new NotSupportedException($"Hash algorithm {algorithmName.Name} is not supported.");
      }
    }

    /// <summary>
    /// Builds an XML namespace manager for the package.xml document.
    /// </summary>
    /// <param name="document"></param>
    /// <returns></returns>
    private static XmlNamespaceManager BuildNamespaceManager(XmlDocument document)
    {
      XmlNamespaceManager nsmgr = new XmlNamespaceManager(document.NameTable);
      nsmgr.AddNamespace(XmlPaths.NamespacePrefix, document.DocumentElement.NamespaceURI);
      return nsmgr;
    }
  }
}

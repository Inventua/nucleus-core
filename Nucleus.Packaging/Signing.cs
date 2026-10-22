using Nucleus.Packaging.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace Nucleus.Packaging;

/// <summary>
/// Class to sign a Nucleus extension package (zip file) by adding a signature to the package.xml file. The signature is a 
/// hash of the contents the files in the zip archive, signed with a code signing certificate. We also include the certificate 
/// chain as part of the signature so that the chain can be validated. 
/// </summary>
/// <remarks>
/// The signature format is similar to an XML Digital Signature, but it is not a full XMLDSig implementation. We do not
/// canonicalize or transform the package.xml file, and we include the other files in the zip archive in the signature 
/// calculation, not just the XML file. The manifest file (package.xml) is parsed and the signature element is removed for 
/// the purposes of generating a content stream for signing).
/// 
/// TERMS:
/// Package: A zip file containing a Nucleus extension, which includes a package.xml manifest file and other files.
/// Manifest: The XML file file that contains the signature, and which will generally also include other information about the package.
/// </remarks>
public class Signing
{
  /// <summary>
  /// The hash algorithm used for signing the package manifest file.
  /// </summary>
  public static readonly HashAlgorithmName SIGNATURE_ALGORITHM_DEFAULT = HashAlgorithmName.SHA256;

  /// <summary>
  /// The padding mode used for signing the package manifest file.
  /// </summary>
  public static readonly RSASignaturePadding SIGNATURE_PADDING_DEFAULT = RSASignaturePadding.Pkcs1;

  /// <summary>
  /// The encoding used for the signature value in the package manifest file.
  /// </summary>
  public const string SIGNATURE_ENCODING = "base64";

  private static XmlWriterSettings PackageWriterSettings = new XmlWriterSettings()
  {
    Indent = true,
    IndentChars = "  ",
    NewLineChars = "\r\n",
    NewLineHandling = NewLineHandling.Replace,

    Encoding = System.Text.Encoding.UTF8,
    CloseOutput = false
  };

  /// <summary>
  /// XML paths used in the manifest (package.xml) file for signing and validation.
  /// </summary>
  private struct XmlPaths
  {
    public const string NamespacePrefix = "package-ns";
    public const string NamespaceUri = "urn:nucleus/schemas/package/1.0";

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

    public struct Attributes
    {
      public const string Algorithm = "algorithm";
      public const string Padding = "padding";
      public const string Encoding = "encoding";
      public const string Date = "date";
    }
  }

  /// <summary>
  /// Signs the specified zip file by adding a signature to the package manifest file (package.xml) using the specified certificate 
  /// identity (thumbprint, serial number, subject key identifier or subject name).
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

    X509Chain certificateChain = LoadCertificateFromStore(certificateIdentity, allowInvalidCertificates);

    Sign(zipFile, packageManifestFilename, SIGNATURE_ALGORITHM_DEFAULT, SIGNATURE_PADDING_DEFAULT, certificateChain, allowInvalidCertificates);
  }

  /// <summary>
  /// Signs the specified zip file by adding a signature to the package manifest file (package.xml) using the specified certificate.
  /// </summary>
  /// <param name="zipFileName"></param>
  /// <param name="packageManifestFilename"></param>
  /// <param name="hashAlgorithmName"></param>
  /// <param name="padding"></param>
  /// <param name="certificateChain"></param>
  /// <param name="allowInvalidCertificates">
  /// Allows invalid certificates to be used for package signing. This option is for use in testing scenarios only and should not 
  /// be used in production.
  /// </param>
  /// <exception cref="InvalidOperationException"></exception>
  public static void Sign(string zipFileName, string packageManifestFilename, HashAlgorithmName hashAlgorithmName, RSASignaturePadding padding, X509Chain certificateChain, Boolean allowInvalidCertificates)
  {
    using (FileStream zipFileStream = new(zipFileName, FileMode.Open, FileAccess.ReadWrite))
    {
      using (ZipArchive archive = new(zipFileStream, ZipArchiveMode.Update))
      {
        Sign(archive, packageManifestFilename, hashAlgorithmName, padding, certificateChain, allowInvalidCertificates);
      }
    }
  }

  /// <summary>
  /// Signs the specified zip archive by adding a signature to the package manifest file (package.xml) using the specified certificate.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <param name="hashAlgorithmName"></param>
  /// <param name="padding"></param>
  /// <param name="certificateChain"></param>
  /// <param name="allowInvalidCertificates">
  /// Allows invalid certificates to be used for package signing. This option is for use in testing scenarios only and should not 
  /// be used in production.
  /// </param>
  /// <exception cref="InvalidOperationException"></exception>
  public static void Sign(ZipArchive archive, string packageManifestFilename, HashAlgorithmName hashAlgorithmName, RSASignaturePadding padding, X509Chain certificateChain, Boolean allowInvalidCertificates)
  {
    // generate the signature
    X509Certificate2 signingCertificate = GetSigningCertificate(certificateChain);
    Signature signature = GenerateSignature(archive, packageManifestFilename, signingCertificate, hashAlgorithmName, padding);

    // write the signature to package.xml (in the zip archive)
    WriteSignature(archive, packageManifestFilename, certificateChain, signature);

    // validate the signature
    if (!ValidateSignature(archive, packageManifestFilename))
    {
      throw new InvalidOperationException("Signature validation failed for the package manifest file: " + packageManifestFilename);
    }

    // validate the certificate chain
    if (!allowInvalidCertificates)
    {
      if (!ValidateCertificateChain(archive, packageManifestFilename))
      {
        throw new InvalidOperationException("Certificate validation failed for the package manifest file: " + packageManifestFilename);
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
  public static X509Chain LoadCertificateFromStore(string certificateIdentity, Boolean allowInvalidCertificate)
  {
    X509Chain certificateChain = FindCertificate(certificateIdentity.Replace(" ", "").Trim(), StoreName.My, StoreLocation.CurrentUser, allowInvalidCertificate);

    // if the certificate is found and is valid, return it
    if (certificateChain != null)
    {
      if (!allowInvalidCertificate)
      {
        CheckCertificate(GetSigningCertificate(certificateChain), certificateIdentity);
      }
    }
    else
    {
      throw new ApplicationException("Cannot find certificate with identity [" + certificateIdentity + "].");
    }

    return certificateChain;
  }


  /// <summary>
  /// Loads a certificate/certificate chain in PFX format from a file. The file may contain a single certificate or a collection (chain) of 
  /// certificates. The method builds a certificate chain from the loaded certificates and validates it before returning.
  /// </summary>
  /// <param name="path"></param>
  /// <param name="allowInvalidCertificate"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  /// <remarks>
  /// This method will succeed if the PFX file contains a single certificate and/or does not include a private key, but the rest of this 
  /// class requires that the certificate has a private key and is a code signing certificate.
  /// </remarks>
  public static X509Chain LoadCertificateFromFile(string path, Boolean allowInvalidCertificate)
  {
    if (System.IO.File.Exists(path))
    {
      X509KeyStorageFlags ephemeralKeySet = (X509KeyStorageFlags)32;
      X509Certificate2Collection certificates = X509CertificateLoader.LoadPkcs12CollectionFromFile(path, string.Empty, ephemeralKeySet, Pkcs12LoaderLimits.Defaults);

      // if the certificate is found and is valid, return it
      if (certificates != null)
      {
        X509Certificate2 certificate = GetSigningCertificate(certificates.OfType<X509Certificate2>());

        if (!allowInvalidCertificate)
        {
          CheckCertificate(certificate, path);
        }

        X509Chain chain = BuildCertificateChain(DateTime.Now);
        chain.ChainPolicy.ExtraStore.AddRange(certificates);
        chain.Build(certificate);

        return chain;
      }
      else
      {
        throw new InvalidOperationException("Cannot load certificate from path [" + path + "].");
      }
    }
    else
    {
      throw new FileNotFoundException("Certificate file not found at path: " + path);
    }
  }

  /// <summary>
  /// Validates the specified certificate by checking that it has a private key and is a code signing certificate.
  /// </summary>
  /// <param name="certificate"></param>
  /// <param name="certificateIdentity"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  private static Boolean CheckCertificate(X509Certificate2 certificate, string certificateIdentity)
  {
    // check that the certificate has a private key          
    if (!certificate.HasPrivateKey)
    {
      throw new InvalidOperationException("The certificate does not have a private key: identity [" + certificateIdentity + "].");
    }

    // check that the certificate is a code signing certificate
    if
    (
      !certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()
        .Any(ext => ext.EnhancedKeyUsages.OfType<Oid>().Any(oid => oid.Value == "1.3.6.1.5.5.7.3.3"))  // 1.3.6.1.5.5.7.3.3 = Code Signing
    )
    {
      throw new InvalidOperationException("The certificate is not a code signing certificate: identity [" + certificateIdentity + "].");
    }

    return true;
  }

  /// <summary>
  /// Reads a certificate from the specified certificate store and location which matches the specified identity, which can be the certificate 
  /// thumbprint, serial number, subject key identifier or subject name.
  /// </summary>
  /// <param name="certificateIdentity"></param>
  /// <param name="allowInvalidCertificate"></param>
  /// <param name="storeName"></param>
  /// <param name="storeLocation"></param>
  /// <returns></returns>
  /// <exception cref="InvalidOperationException"></exception>
  private static X509Chain FindCertificate(string certificateIdentity, StoreName storeName, StoreLocation storeLocation, Boolean allowInvalidCertificate)
  {
    List<X509Certificate2> certificates = [];

    using (X509Store certificateStore = new(storeName, storeLocation))
    {
      certificateStore.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);

      // find the certificate
      foreach (X509FindType searchType in new[] { X509FindType.FindByThumbprint, X509FindType.FindBySerialNumber, X509FindType.FindBySubjectKeyIdentifier, X509FindType.FindBySubjectName })
      {
        X509Certificate2Collection foundCertificates = certificateStore.Certificates.Find(searchType, certificateIdentity, false);
        if (foundCertificates.Count > 0)
        {
          certificates.AddRange(foundCertificates.OfType<X509Certificate2>());
        }
      }

      certificateStore.Close();
    }

    if (certificates.Count == 1)
    {
      X509Chain chain = BuildCertificateChain(storeLocation, DateTime.Now);

      if (!allowInvalidCertificate && !chain.Build(certificates.First()))
      {
        throw new CertificateException($"Certificate is not valid: identity [{certificateIdentity}].", chain.ChainStatus);
      }

      return chain;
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
  /// Generates a signature for the package using the specified certificate.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <param name="signingCertificate"></param>
  /// <param name="hashAlgorithmName"></param>
  /// <param name="padding"></param>
  /// <returns></returns>
  private static Signature GenerateSignature(ZipArchive archive, string packageManifestFilename, X509Certificate2 signingCertificate, HashAlgorithmName hashAlgorithmName, RSASignaturePadding padding)
  {
    // calculate the hash of the files inside the ZIP file, with special handling for package.xml (ignore the signature section)
    MemoryStream input = BuildPayload(archive, packageManifestFilename);

    using (HashAlgorithm hashAlgorithm = CreateHashAlgorithm(hashAlgorithmName))
    {
      // calculate the hash
      byte[] hash = hashAlgorithm.ComputeHash(input);

      // this is a deliberate use of "var" to avoid a "System.InvalidCastException: '[A]System.Security.Cryptography.RSACng cannot be cast
      // to [B]System.Security.Cryptography.RSACng. Type A originates from 'System.Core, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089'
      // in the context 'Default' at location 'C:\WINDOWS\Microsoft.Net\assembly\GAC_MSIL\System.Core\v4.0_4.0.0.0__b77a5c561934e089\System.Core.dll'. Type
      // B originates from 'System.Security.Cryptography.Cng, Version=4.3.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a' in the context 'LoadFrom' at
      // location 'C:\Development\Inventua\Nucleus\Developer Tools\Nucleus.DeveloperTools.MSBuild\bin\Debug\netstandard2.0\System.Security.Cryptography.Cng.dll'.'
      using (var rsa = signingCertificate.GetRSAPrivateKey())
      {
        // sign the hash with the private key
        return new()
        {
          Value = rsa.SignHash(hash, hashAlgorithmName, padding),
          Algorithm = hashAlgorithmName.Name,
          Padding = padding.ToString(),
          Date = DateTime.UtcNow,
          Encoding = SIGNATURE_ENCODING
        };
      }
    }
  }

  /// <summary>
  /// Returns whether the package manifest file in the zip archive has a signature element. 
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  /// <exception cref="ArgumentNullException"></exception>
  /// <exception cref="ArgumentException"></exception>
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
    ZipArchiveEntry entry = GetPackageManifestEntry(archive, packageManifestFilename);

    using (Stream entryStream = entry.Open())
    {
      XDocument package = ReadPackageXml(entryStream);
      XmlNamespaceManager namespaceManager = BuildNamespaceManager(package);
      XElement signatureNode = package.XPathSelectElement(XmlPaths.Paths.PackageSignature, namespaceManager);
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
    Signature signature = ReadSignatureFromPackage(archive, packageManifestFilename);

    X509Certificate2 certificate = ReadSigningCertificateFromPackage(archive, packageManifestFilename);

    Stream input = BuildPayload(archive, packageManifestFilename);

    using (HashAlgorithm hashAlgorithm = CreateHashAlgorithm(CreateHashAlgorithmName(signature.Algorithm)))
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
        return rsa.VerifyHash(hash, signature.Value, CreateHashAlgorithmName(signature.Algorithm), CreatePadding(signature.Padding));
      }
    }
  }

  private static HashAlgorithmName CreateHashAlgorithmName(string name)
  {
    return new(name);
  }

  private static RSASignaturePadding CreatePadding(string name)
  {
    if (name == RSASignaturePadding.Pkcs1.ToString())
    {
      return RSASignaturePadding.Pkcs1;
    }
    else if (name == RSASignaturePadding.Pss.ToString())
    {
      return RSASignaturePadding.Pss;
    }
    else
    {
      throw new ArgumentException("Invalid padding name: " + name, nameof(name));
    }
  }

  /// <summary>
  /// Builds a stream which consists of the contents of the files in the zip archive, including a "normalized" version of the manifest which 
  /// has the signature element removed. The returned stream is used as input for generating the hash used by the signing process.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  private static MemoryStream BuildPayload(ZipArchive archive, string packageManifestFilename)
  {
    MemoryStream payload = new();

    foreach (ZipArchiveEntry entry in archive.Entries.OrderBy(zipEntry => zipEntry.Name, StringComparer.OrdinalIgnoreCase))
    {
      using (Stream entryStream = entry.Open())
      {
        if (entry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
        {
          // Read the package.xml file 
          // Remove any existing signature, and add to the payload stream.
          XDocument package = ReadPackageXml(entryStream);
          XmlNamespaceManager nsManager = BuildNamespaceManager(package);

          // remove the signature element
          XElement signatureElement = package.XPathSelectElement(XmlPaths.Paths.PackageSignature, nsManager);
          signatureElement?.Remove();

          // use an XmlWriter to ensure that the XML is formatted consistently 
          using (XmlWriter writer = XmlWriter.Create(payload, PackageWriterSettings))
          {
            package.Save(writer);
          }
        }
        else
        {
          entryStream.CopyTo(payload);
        }
      }
    }

    payload.Position = 0;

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
  public static Signature ReadSignatureFromPackage(ZipArchive archive, string packageManifestFilename)
  {
    ZipArchiveEntry entry = GetPackageManifestEntry(archive, packageManifestFilename);

    using (Stream entryStream = entry.Open())
    {
      XDocument package = ReadPackageXml(entryStream);
      XmlNamespaceManager nsManager = BuildNamespaceManager(package);
      XElement signatureNode = package.XPathSelectElement(XmlPaths.Paths.PackageSignature, nsManager);
      if (signatureNode == null)
      {
        throw new InvalidOperationException("Signature element not found in the package.xml file.");
      }
      XElement signatureValueNode = signatureNode.Element(XName.Get(XmlPaths.Elements.SignatureValueElement, package.Root.Name.NamespaceName));
      if (signatureValueNode == null)
      {
        throw new InvalidOperationException("Signature value element not found in the signature element.");
      }

      return new()
      {
        Algorithm = signatureNode.Attribute(XName.Get(XmlPaths.Attributes.Algorithm)).Value,
        Padding = signatureNode.Attribute(XName.Get(XmlPaths.Attributes.Padding)).Value,
        Date = XmlConvert.ToDateTime(signatureNode.Attribute(XName.Get(XmlPaths.Attributes.Date)).Value, XmlDateTimeSerializationMode.Utc),
        Encoding = signatureNode.Attribute(XName.Get(XmlPaths.Attributes.Encoding)).Value,
        Value = Convert.FromBase64String(signatureValueNode.Value)
      };
    }
  }

  /// <summary>
  /// Creates a certificate chain object. The certificate chain object is used to validate a certificate.
  /// </summary>
  /// <param name="storeLocation"></param>
  /// <param name="signatureDate"></param>
  /// <returns></returns>
  private static X509Chain BuildCertificateChain(StoreLocation storeLocation, DateTime signatureDate)
  {
    X509Chain chain = new(storeLocation == StoreLocation.LocalMachine)
    {
      ChainPolicy = new()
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

    return chain;
  }

  /// <summary>
  /// Creates a certificate chain object. The certificate chain object is used to validate a certificate.
  /// </summary>
  /// <param name="signatureDate"></param>
  /// <returns></returns>
  private static X509Chain BuildCertificateChain(DateTime signatureDate)
  {
    X509Chain chain = new()
    {
      ChainPolicy = new()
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
            X509VerificationFlags.IgnoreEndRevocationUnknown |
            X509VerificationFlags.AllowUnknownCertificateAuthority
      }
    };

    return chain;
  }

  /// <summary>
  /// Validates the certificate chain of the package manifest file in the zip archive. This method reads the signing certificate and
  /// certificate chain from the package manifest file (package.xml) and builds a certificate chain to validate the signature.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  /// <exception cref="CertificateException"></exception>
  public static Boolean ValidateCertificateChain(ZipArchive archive, string packageManifestFilename)
  {
    X509Certificate2 signatureCertificate = ReadSigningCertificateFromPackage(archive, packageManifestFilename);
    IEnumerable<X509Certificate2> chainCertificates = ReadCertificateChainFromManifest(archive, packageManifestFilename);
    Signature signature = ReadSignatureFromPackage(archive, packageManifestFilename);

    X509Chain chain = BuildCertificateChain(signature.Date);
    chain.ChainPolicy.ExtraStore.AddRange(chainCertificates.ToArray());

    if (!chain.Build(signatureCertificate))
    {
      throw new CertificateException($"Certificate chain is invalid.", chain.ChainStatus);
    }

    return true;
  }

  /// <summary>
  /// Reads the signature chain from the manifest file specified by <paramref name="packageManifestFilename"/> (usually package.xml) 
  /// in the specified zip archive.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  /// <exception cref="FileNotFoundException">The manifest file is not present in the archive.</exception>
  /// <exception cref="InvalidOperationException">The manifest file does not have a signature element.</exception>
  private static IEnumerable<X509Certificate2> ReadCertificateChainFromManifest(ZipArchive archive, string packageManifestFilename)
  {
    List<X509Certificate2> results = [];

    ZipArchiveEntry entry = GetPackageManifestEntry(archive, packageManifestFilename);

    using (Stream entryStream = entry.Open())
    {
      XDocument package = ReadPackageXml(entryStream);
      XmlNamespaceManager nsManager = BuildNamespaceManager(package);
      XElement certificateNode = package.XPathSelectElement(XmlPaths.Paths.SigningCertificate, nsManager);
      if (certificateNode == null)
      {
        throw new InvalidOperationException($"{XmlPaths.Paths.SigningCertificate} element not found in the package.xml file.");
      }

      results.Add(new X509Certificate2(Convert.FromBase64String(certificateNode.Value)));

      foreach (XElement chainCertificate in package.XPathSelectElements(XmlPaths.Paths.ChainCertificates, nsManager))
      {
        results.Add(new X509Certificate2(Convert.FromBase64String(chainCertificate.Value)));
      }
    }

    return results;
  }

  /// <summary>
  /// Reads the certificate from the package.xml file in the zip archive.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  /// <exception cref="FileNotFoundException"></exception>
  /// <exception cref="InvalidOperationException"></exception>
  public static X509Certificate2 ReadSigningCertificateFromPackage(ZipArchive archive, string packageManifestFilename)
  {
    ZipArchiveEntry entry = GetPackageManifestEntry(archive, packageManifestFilename);

    using (Stream entryStream = entry.Open())
    {
      XDocument package = ReadPackageXml(entryStream);
      XmlNamespaceManager nsManager = BuildNamespaceManager(package);
      XElement certificateNode = package.XPathSelectElement(XmlPaths.Paths.SigningCertificate, nsManager);
      if (certificateNode == null)
      {
        throw new InvalidOperationException($"{XmlPaths.Paths.SigningCertificate} element not found in the package.xml file.");
      }

      return new X509Certificate2(Convert.FromBase64String(certificateNode.Value));
    }
  }

  /// <summary>
  /// Gets the publisher from the subject name of the certificate used to sign the package manifest file in the zip archive.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  public static string GetPublisherFromSigningCertificate(ZipArchive archive, string packageManifestFilename)
  {
    X509Certificate2 certificate = ReadSigningCertificateFromPackage(archive, packageManifestFilename);
    return certificate.GetNameInfo(X509NameType.SimpleName, false);
  }

  /// <summary>
  /// Reads the package.xml file from the zip archive and returns it as an XmlDocument.
  /// </summary>
  /// <param name="input"></param>
  /// <returns></returns>
  private static XDocument ReadPackageXml(Stream input)
  {
    return XDocument.Load(input);
  }

  /// <summary>
  /// Gets the signing certificate from the certificate chain by checking for a certificate which has an "Code Signing" extended
  /// key usage attribute.
  /// </summary>
  /// <param name="certificateChain"></param>
  /// <returns></returns>
  private static X509Certificate2 GetSigningCertificate(X509Chain certificateChain)
  {
    return GetSigningCertificate
    (
      certificateChain.ChainElements.OfType<X509ChainElement>()
      .Select(element => element.Certificate)
    );
  }

  /// <summary>
  /// Gets the signing certificate from a list of certificates by checking for a certificate which has an "Code Signing" extended 
  /// key usage attribute.
  /// </summary>
  /// <param name="certificateChain"></param>
  /// <returns></returns>
  private static X509Certificate2 GetSigningCertificate(IEnumerable<X509Certificate2> certificateChain)
  {
    return certificateChain.Where
    (
      certificate => certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()
        .Any
        (
          ext => ext.EnhancedKeyUsages.OfType<Oid>()
            .Any(oid => oid.Value == "1.3.6.1.5.5.7.3.3")   // 1.3.6.1.5.5.7.3.3 = Code Signing
        )
    ).FirstOrDefault();
  }

  /// <summary>
  /// Gets the package manifest <see cref="ZipArchiveEntry">entry</see> from the specified zip archive. The manifest filename 
  /// is specifed by <paramref name="packageManifestFilename"/>.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <returns></returns>
  /// <exception cref="FileNotFoundException"></exception>
  public static ZipArchiveEntry GetPackageManifestEntry(ZipArchive archive, string packageManifestFilename)
  {
    ZipArchiveEntry entry = archive.Entries
      .Where(zipEntry => zipEntry.FullName.Equals(packageManifestFilename, StringComparison.OrdinalIgnoreCase))
      .FirstOrDefault();

    if (entry == null)
    {
      throw new FileNotFoundException("Package manifest file not found in the zip archive.", packageManifestFilename);
    }

    return entry;
  }

  /// <summary>
  /// Writes the signature to the package.xml file in the zip archive.
  /// </summary>
  /// <param name="archive"></param>
  /// <param name="packageManifestFilename"></param>
  /// <param name="certificateChain"></param>
  /// <param name="signature"></param>
  private static void WriteSignature(ZipArchive archive, string packageManifestFilename, X509Chain certificateChain, Signature signature)
  {
    ZipArchiveEntry entry = GetPackageManifestEntry(archive, packageManifestFilename);

    using (Stream entryStream = entry.Open())
    {
      // Read the package.xml file 
      XDocument package = ReadPackageXml(entryStream);

      // if a signature element already exists, remove it
      XmlNamespaceManager nsManager = BuildNamespaceManager(package);
      XElement signatureElement = package.XPathSelectElement(XmlPaths.Elements.SignatureElement, nsManager);
      signatureElement?.Remove();

      // create the signature element
      signatureElement = BuildElement(XmlPaths.NamespaceUri, XmlPaths.Elements.SignatureElement); // new(XmlPaths.NamespacePrefix + XmlPaths.Elements.SignatureElement);

      signatureElement.SetAttributeValue(XmlPaths.Attributes.Algorithm, signature.Algorithm);
      signatureElement.SetAttributeValue(XmlPaths.Attributes.Padding, signature.Padding);
      signatureElement.SetAttributeValue(XmlPaths.Attributes.Encoding, signature.Encoding);
      signatureElement.SetAttributeValue(XmlPaths.Attributes.Date, XmlConvert.ToString(signature.Date, XmlDateTimeSerializationMode.Utc));

      // create and add the signature value element to the signature element
      XElement signatureValueElement = BuildElement(XmlPaths.NamespaceUri, XmlPaths.Elements.SignatureValueElement); // new(XName.Get(XmlPaths.NamespacePrefix + XmlPaths.Elements.SignatureValueElement));
      signatureValueElement.Value = Convert.ToBase64String(signature.Value);

      signatureElement.Add(signatureValueElement);

      // create and add the certificate element to the signature element
      XElement signingCertificateElement = BuildElement(XmlPaths.NamespaceUri, XmlPaths.Elements.SigningCertificateElement);
      X509Certificate2 signingCertificate = GetSigningCertificate(certificateChain);
      // Export(X509ContentType.Cert) exports public information only (not the private key)
      signingCertificateElement.Value = Convert.ToBase64String(signingCertificate.Export(X509ContentType.Cert));

      signatureElement.Add(signingCertificateElement);

      // create and add the certificate element to the signature element
      XElement certificateChainElement = BuildElement(XmlPaths.NamespaceUri, XmlPaths.Elements.CertificateChainElement);

      X509Chain chain = BuildCertificateChain(DateTime.Now);

      // use the extra store certificates from the code signing certificate chain
      chain.ChainPolicy.ExtraStore.AddRange(certificateChain.ChainPolicy.ExtraStore);

      if (chain.Build(signingCertificate))
      {
        if (chain.ChainElements.Count >= 2) // at least the certificate itself and one CA certificate
        {
          foreach (X509ChainElement chainElement in chain.ChainElements)
          {
            if (!chainElement.Certificate.Equals(signingCertificate))  // skip the certificate itself
            {
              XElement caChainElement = BuildElement(XmlPaths.NamespaceUri, XmlPaths.Elements.CertificateChainCertificateElement);
              caChainElement.Value = Convert.ToBase64String(chainElement.Certificate.Export(X509ContentType.Cert));

              certificateChainElement.Add(caChainElement);
            }
          }
        }
        else
        {
          // No certificate authority chain found
          throw new CertificateException("No certificate authority found for the certificate used to sign the package manifest file.", chain.ChainStatus);
        }
      }
      else
      {
        // No certificate authority found
        throw new CertificateException("Invalid Certificate chain.", chain.ChainStatus);
      }

      // add the certificate authority element to the signature element
      //signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n    "));
      signatureElement.Add(certificateChainElement);
      //signatureElement.AppendChild(xmlDoc.CreateSignificantWhitespace("\n"));

      // add the signature element to the package
      XElement packageElement = package.XPathSelectElement(XmlPaths.Paths.Package, nsManager);

      packageElement.Add(signatureElement);

      // write the edited xml document to the zip archive
      entryStream.Position = 0; // Reset the entry stream position

      using (XmlWriter writer = XmlWriter.Create(entryStream, PackageWriterSettings))
      {
        package.Save(writer);
      }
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
  private static XmlNamespaceManager BuildNamespaceManager(XDocument document)
  {
    //XmlNamespaceManager nsmgr = new(document.CreateNavigator().NameTable);
    XmlNamespaceManager nsmgr = new(new NameTable());
    nsmgr.AddNamespace(XmlPaths.NamespacePrefix, XmlPaths.NamespaceUri);
    return nsmgr;
  }

  /// <summary>
  /// Builds an XElement with the specified namespace prefix and element name.
  /// </summary>
  /// <param name="namespaceUri"></param>
  /// <param name="elementName"></param>
  /// <returns></returns>
  private static XElement BuildElement(string namespaceUri, string elementName )
  {
    XNamespace ns = namespaceUri;
    return new XElement(ns + elementName);
  }
}

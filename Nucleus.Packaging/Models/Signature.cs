using System;

namespace Nucleus.Packaging.Models;

/// <summary>
/// Represents a digital signature for a package.
/// </summary>
public class Signature
{
  /// <summary>
  /// Gets or sets the signature bytes.
  /// </summary>
  public byte[] Value { get; set; }

  /// <summary>
  /// Gets or sets the algorithm used for the signature. This value should match an existing <seealso href="https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.hashalgorithmname">HashAlgorithmName</seealso>.
  /// </summary>
  public string Algorithm { get; set; }

  /// <summary>
  /// Gets or sets the padding used in the signature. This value should match an existing <seealso href="https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rsasignaturepadding">RSASignaturePadding</seealso>.
  /// </summary>
  public string Padding { get; set; }

  /// <summary>
  /// Gets or sets the encoding used for the signature in XML. In the current implementation, this is always "base64".
  /// </summary>
  public string Encoding { get; set; }

  /// <summary>
  /// Gets or sets the date when the signature was created. This value is used when validating the signature to ensure the certificate which was used
  /// to generate the signature had not expired on the date that the signature was generated.
  /// </summary>
  public DateTime Date { get; set; }

}

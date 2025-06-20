using System;
using System.Collections.Generic;

namespace Nucleus.Abstractions.Models.Extensions;

/// <summary>
/// Package validation result returned by the extension manager .ValidatePackage method.
/// </summary>
public class PackageResult
{
  /// <summary>
  /// Indicates whether the package is valid
  /// </summary>
  public Boolean IsValid { get; init; }
  /// <summary>
  /// Name of automatically generated temporary file (copy)
  /// </summary>
  public string FileId { get; init; }

  /// <summary>
  /// Parsed package data
  /// </summary>
  public Package Package { get; init; }

  /// <summary>
  /// Signature validation results.
  /// </summary>
  public class SignatureResult
  {
    /// <summary>
    /// Indicates whether the package is signed.
    /// </summary>
    public Boolean IsSigned { get; set; }

    /// <summary>
    /// Indicates whether the signature is valid.
    /// </summary>
    public Boolean IsSignatureValid { get; set; }

    /// <summary>
    /// The signature date.
    /// </summary>
    public DateTime Date { get; set; }

    /// <summary>
    /// Name of the certificate used to sign the package.
    /// </summary>
    public string SignedBy { get; set; }

    /// <summary>
    /// List of errors found during signature validation.
    /// </summary>
    public List<string> SignatureErrors { get; set; } = [];
  }

  /// <summary>
  /// Signature validation result.
  /// </summary>
  public SignatureResult SignatureValidation { get; init; }

  /// <summary>
  /// Package readme
  /// </summary>
  public string Readme { get; init; }

  /// <summary>
  /// Package license
  /// </summary>
  public string License { get; init; }

  /// <summary>
  /// Validation result
  /// </summary>
  public List<string> Messages { get; init; } = [];

}

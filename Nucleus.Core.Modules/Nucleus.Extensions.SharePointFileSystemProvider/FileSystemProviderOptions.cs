namespace Nucleus.Extensions.SharePointFileSystemProvider;

/// <summary>
/// Custom options for the SharePoint <see cref="FileSystemProvider"/>.
/// </summary>
/// <remarks>
/// Authentication options include Client Secret and Certificate based authentication. Certificate based authentication can use a specified certificate file, or 
/// a certificate from the certificate store. You should only specify one of ClientSecret, CertificateFile or CertificateIdentity.
/// </remarks>
public class FileSystemProviderOptions
{
  /// <summary>
  /// URL of the Graph API authority endpoint. Use this to override the default (https://login.microsoftonline.com/), which is the Azure Public cloud.To 
  /// use the Azure Government cloud, set this to "https://login.microsoftonline.us/". Other options include "https://login.microsoftonline.de/" for the 
  /// German cloud and "https://login.chinacloudapi.cn/" for the China cloud.
  /// </summary>
  /// <remarks>
  /// You can also override the default by setting the environment variable "AZURE_AUTHORITY_HOST".
  /// </remarks>
  public string CloudUrl { get; set; }

  /// <summary>
  /// Tenant ID of the Azure AD tenant where the application is registered.
  /// </summary>
  public string TenantId { get; set; }

  /// <summary>
  /// Application (client) ID of the registered application in Microsoft Entra ID.
  /// </summary>
  public string ClientId { get; set; }

  /// <summary>
  /// Client secret for the application. 
  /// </summary>
  public string ClientSecret { get; set; }

  /// <summary>
  /// Path to the certificate file. This can be a .pfx or .pem file.
  /// </summary>
  public string CertificateFile { get; set; }

  /// <summary>
  /// Password for the certificate file. This can be empty if the certificate does not require a password.
  /// </summary>
  public string CertificatePassword { get; set; }

  /// <summary>
  /// Thumbprint, Serial Number, Key Identifier or Subject name of the certificate in the certificate store.
  /// </summary>
  /// <remarks>
  /// The certificate must be in the LocalMachine/Personal("My") store.
  /// </remarks>
  public string CertificateIdentity{ get; set; }

}

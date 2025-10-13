namespace Nucleus.Extensions.SharePointFileSystemProvider;

/// <summary>
/// Custom options for the <see cref="FileSystemProvider"/>.
/// </summary>
public class FileSystemProviderOptions
{
  public string RootPath { get; set; }
  
  public string CloudUrl { get; set; }

  public string TenantId { get; set; }
  public string ClientId { get; set; }



  public string ClientSecret { get; set; }

  public string Certificate { get; set; }
  public string CertificatePassword { get; set; }

}

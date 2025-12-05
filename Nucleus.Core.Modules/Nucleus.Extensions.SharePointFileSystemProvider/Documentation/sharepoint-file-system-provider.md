## SharePoint File System Provider
The SharePoint File System Provider extension is a file system provider which allows you to use files stored in [Microsoft SharePoint](https://www.microsoft.com/en-au/microsoft-365/sharepoint/collaboration) with Nucleus.

The SharePoint File System Provider allows Nucleus to connect to SharePoint document libraries and access the files stored in SharePoint. You 
can manage folders and files in SharePoint from within Nucleus, and use SharePoint as a storage location for site files.

> In most cases, the SharePoint File System Provider will be used as a secondary file system provider, with one of the other File System Providers used 
as your main File System Provider. The SharePoint File System Provider would be used to provide access to files which are stored in SharePoint, so that 
you are not duplicating files in multiple locations.

## Setup

### Entra ID Setup

Navigate to the [Microsoft Entra ID portal](https://entra.microsoft.com/).

#### Create an App Registration
- Click "App registration" in the left-hand menu, then click "New registration".
  - Name: Choose a name to describe your application, like "SharePoint Access for `your-site-name`"
  - Supported Account Types: Choose "Accounts in this organizational directory only - Single tenant)"
  - Redirect URI: Not required, unless you are using the App Registration for other purposes.

#### App Registration: Create Certificates and Secrets 
- Click "Client Credentials" in the Overview page, or click "Certificates and Secrets" in the left-hand menu.
- Choose whether you want to use a certificate or client secret and perform one of the following steps.
	- Option 1: Add a client secret. Note the expiry date and set a reminder for yourself, as you will need to issue a new secret and 
configure Nucleus to use it before the old one expires. You must copy and store the client secret immediately, as it can only 
be viewed immediately after creation.  
	- Option 2: Add a certificate. Refer to [Add a certificate to an app by using Microsoft Graph](https://learn.microsoft.com/en-us/graph/applications-how-to-add-certificate) 
	for more information. Your certificate will need to be saved in pfx format (as a file), or be installed in the `Local Machine/Personal` certificate store of your web server.

#### App Registration: API Permissions
- Click "API Permissions" in the left-hand menu
- Click "Add a permission".  In the Add a permission pane, select Microsoft Graph (the first option). DO NOT CHOOSE SHAREPOINT. The user 
interface is misleading - the Sharepoint section has permissions with the same names, but they are not the same as 
the permissions in the Microsoft Graph > Sites section.
- Click "Application Permissions" (do not click Delegated Permissions)
- When prompted to select permissions, scroll down to "Sites". This section is for Sharepoint permissions.
- Add `Sites.ReadWrite.All`
- Click "Grant admin consent for [your tenant name]"

#### App Registration: Collect information
- Copy the "Directory (tenant) ID". This is the TenantID that you will use in Nucleus settings.
- Copy the "Application (client) ID". This is the ClientID that you will use in Nucleus settings.
- If you have chosen to use a client secret, you will have already recorded it when you created it.
- If you have chosen to use a certificate, you will need to save the certificate from the certificate store as a pfx file in a location that your, 
web server can access, or install it into your Local Machine/Personal certificate store. You will need the certificate thumbprint to configure Nucleus.

### Nucleus Settings
If you are setting up a new instance of Nucleus, you can add the SharePoint File System Provider from the setup wizard. If you already have an instance 
of Nucleus, you will need to edit your your `appSettings.{environment}.json` file.

In your `appSettings.{environment}.json` file, you will need to add an entry to the Nucleus:FileSystems:Providers section:

> Refer to the Nucleus [Configuration Reference](https://www.nucleus-cms.com/configuration-reference/) for information on configuration files.

{.file-name}
### Nucleus:FileSystems:Providers
```
{
  "Key": "my-company-sharepoint",
  "Name": "Sharepoint",
  "ProviderType": "Nucleus.Extensions.SharePointFileSystemProvider.FileSystemProvider,Nucleus.Extensions.SharePointFileSystemProvider",
  "TenantId": "your-azure-tenant-id",
  "ClientId": "your-app-registration-id",
  "ClientSecret": "your-secret",
  "CertificateFile": "C:\path\to\your\certificate.pfx",
  "CertificateIdentity": "your-certificate-thumbprint"
}
```

{.table-25-75}
| Setting                   | Description                                                                          |
|---------------------------|--------------------------------------------------------------------------------------|
| TenantID                  | Your Azure Directory (tenant) ID. You can view this value in the App Registrations - Overview page in the [Microsoft Entra ID portal](https://entra.microsoft.com/). |
| ClientID                  | The Application (client) ID for your App Registration. You can view this value in the App Registrations - Overview page. |
| One of:                   |                              |
| - ClientSecret            | The client secret from your App Registration (if you are using a client secret). |
| - CertificateFile         | The path and file name of your certificate, which must be in pfx format.
| - CertificateIdentity     | The thumbprint, serial number, subject key identifier or subject name of your certificate, which must be stored in the Local Machine/Personal certificate store. |
| CertificatePassword       | This option can be used with the CertificateFile option to specify a password, if your .pfx file is password-protected. |


## Limitations

### Site Home Directory
The SharePoint File System Provider does not support the "Site Home Directory" property. The home directory setting for your
site will be ignored. The RootPath configuration file setting is also not available for the SharePoint File System Provider. This 
is because SharePoint document libraries are internally identified by an Id, not a user-friendly name or path.

### Direct Links
The "download" link provided by the Graph API/Sharepoint is a short-lived URL that expires after a few minutes. Also, SharePoint 
responds with a content-disposition header which forces a download rather than allowing the browser to display the file inline - so 
we can't use the download link (url) as a direct link to resources hosted in SharePoint.

Instead of using a direct link, the SharePoint file system provider generates a URL which is directed to the Nucleus File Controller, which acts as an 
intermediary to stream the file from SharePoint to the browser. This is slower than using a direct link Url, so you should not use SharePoint to host 
frequently-accessed files like site logo images, CSS files or JavaScript files. 

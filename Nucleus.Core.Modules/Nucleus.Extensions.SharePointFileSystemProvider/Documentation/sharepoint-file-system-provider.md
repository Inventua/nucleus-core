
## Limitations

### Site Home Directory
The SharePoint File System Provider does not support "Site Home Directory". The home directory setting for your
site will be ignored. 

### Direct Links
The "download" link provided by the Graph API/Sharepoint is a short-lived URL that expires after a few minutes, and also it 
responds with a content-disposition header which forces a download rather than allowing the browser to display the file inline.

The SharePoint file system provider generates a URL which is directed to the Nucleus File Controller which acts as an 
intermediary to stream the file from SharePoint to the browser.

This is slower than using a direct link Url, so you should not use SharePoint to host frequently-accessed files like site 
logo images, CSS files or JavaScript files. 

## Setup

### Permissions

Azure Portal -> Entra ID - > App registrations -> Your App -> API permissions -> Add a permission 

In the Add a permission pane, select Microsoft Graph. DO NOT CHOOSE SHAREPOINT. 

The user interface is misleading - the Sharepoint section has permissions with the same names, but they are not the same as 
the permissions in the Microsoft Graph > Sharepoint section.


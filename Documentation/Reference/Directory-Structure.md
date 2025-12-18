# Directory Structure 
This document provides an overview of the directory structure used by an installed instance of Nucleus.

| Folder           | Description                                                 |
|------------------|-------------------------------------------------------------|
| /                | The top-level folder contains configuration files, readme/license files and _ViewImports.cshtml/_ViewStart.cshtml|
| bin              | The `bin` folder contains compiled Nucleus assemblies and third-party components.   |
| Extensions       | Nucleus Extensions are installed to sub-folders of the Extensions folder. Extensions folders contain their own `bin` folder which contains the compiled assemblies and third-party components used by the extension. Each Extension folder may also contain static files, views and any other files required by the extension.  |
| Resources        | Nucleus static resources (javascript, stylesheets, images)  |
| Setup            | Files used by the setup wizard.  |
| Shared           | Files which are used by Nucleus, but are not resources which are generally downloaded by a browser.  |
| Utils            | Installation scripts, templates and other utilities. |
| wwwroot          | Static resources used by Blazor.  |

> When upgrading, you can delete the `bin`, `Resources`, `Setup`, `Shared`, `Utils` and `wwwroot` folders 
before you un-zip the new version of Nucleus. 

## Extension Folder Structure
Each extension is installed to a sub-folder of the `Extensions` folder. The structure of an extension folder is as follows:

| Folder           | Description                                                 |
|------------------|-------------------------------------------------------------|
| /                | The top-level folder contains the extension manifest file (`package.xml`), readme/license files and can contain other files required by the extension.|
| bin              | The `bin` folder contains compiled extension assemblies and third-party components.   |
| Views            | Razor views used by the extension.  |
| Pages            | Razor pages used by the extension.  |

> The `Views` and `Pages` folders are optional and may not be present in all extensions. When you use the 
RazorCompileOnBuild feature of .NET, the views and pages are compiled into the extension assembly and do 
not need to be present as separate files. When you use the GenerateEmbeddedFilesManifest feature of .NET and 
set resource files to "EmbeddedResource", static files can also be embedded in the extension assembly and do not
need to be present as separate files.

Nucleus.WebAssembly is used to support Blazor WebAssembly components in Nucleus.

- It generates the WASM net core framework in \wwwroot\_framework, which is consumed by Nucleus.Web, because it has this
  project as a project reference.
- The code in Program.cs runs client-side (in the browser), and dynamically loads web assemblies for extensions.

Web Assemblies are added by using the Nucleus.ViewFeatures.HtmlHelpers.AddWebAssemblyHtmlHelper helper. This emits javascript 
which calls Page.AddWasmRuntimeAssemblies (in nucleus-shared.js) to populate the (private) Page._WasmRuntimeAssemblies property, 
which is returned by the Page.WasmRuntimeAssemblies() function.

Program.cs calls the Page.WasmRuntimeAssemblies() function and loads the assemblies.
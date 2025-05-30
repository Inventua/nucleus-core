# Paging Control

## Overview

The `PagingControl` control (View Component) provides a reusable user interface (button) for navigating through 
pages of content in a web application.

## Usage

Add a Paging control to your Razor view using code like this:

```
@await Component.InvokeAsync(typeof(Nucleus.ViewFeatures.Controls.PagingControl), new 
{ 
  model = Model.ApiKeys, 
  propertyName = "ApiKeys", 
  renderMode = Nucleus.ViewFeatures.ViewModels.PagingControl.RenderModes.Compact 
})
```

### Parameters
{.table-25-75}
|                         |                                                                                            | 
|-------------------------|--------------------------------------------------------------------------------------------| 
| model                   |  The [paging settings](/api-documentation/Nucleus.Abstractions.xml/Nucleus.Abstractions.Models.Paging.PagingSettings) model containing paging information. | 
| propertyName            |  The property name used for model binding and state management.  | 
| renderMode              |  The [render mode](/api-documentation/Nucleus.ViewFeatures.xml/Nucleus.ViewFeatures.ViewModels.PagingControl.RenderModes/) for the paging control (default is Standard). | 

## Notes
- The [PagedResult<TEntity>](/api-documentation/Nucleus.Abstractions.xml/Nucleus.Abstractions.Models.Paging.PagedResultT0/) class 
inherits the [paging settings](/api-documentation/Nucleus.Abstractions.xml/Nucleus.Abstractions.Models.Paging.PagingSettings) 
class and also represents a list of results of type `TEntity`. For an example, see the List method in the 
[Publish Module data provider](https://github.com/Inventua/nucleus-core/blob/3fd0b1abdafc2ec8280f8537738c3723b5d40e40/Nucleus.Core.Modules/Nucleus.Modules.Publish/DataProviders/ArticlesDataProvider.cs).

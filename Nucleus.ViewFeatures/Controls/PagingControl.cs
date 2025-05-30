using Microsoft.AspNetCore.Mvc;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Paging;

namespace Nucleus.ViewFeatures.Controls;

/// <summary>
/// Represents a view component for rendering a paging control in Razor views.
/// </summary>
/// <remarks>
/// The <see cref="PagingControl"/> is a view component that provides a UI for paging through data sets. 
/// It should not be instantiated directly. Instead, use <c>Component.InvokeAsync</c> to render the control in a Razor view.
/// The control accepts a <see cref="PagingSettings"/> model, a property name, and an optional render mode.
/// </remarks>
/// <example>
/// Example usage in a Razor view:
/// <code>
/// @await Component.InvokeAsync(typeof(Nucleus.ViewFeatures.Controls.PagingControl), new { model = @Model.ApiKeys, propertyName = "ApiKeys", renderMode = Nucleus.ViewFeatures.ViewModels.PagingControl.RenderModes.Compact })
/// </code>
/// </example>
[ViewComponent(Name = "PagingControl")]
public class PagingControl : ViewComponent
{
  private Context Context { get; }

  /// <summary>
  /// Initializes a new instance of the <see cref="PagingControl"/> class using dependency injection.
  /// </summary>
  /// <param name="Context">The current Nucleus <see cref="Context"/>.</param>
  public PagingControl(Context Context)
  {
    this.Context = Context;
  }

  /// <summary>
  /// Renders the paging control view component.
  /// </summary>
  /// <param name="model">The paging settings model containing paging information.</param>
  /// <param name="propertyName">The property name used for model binding and state management.</param>
  /// <param name="renderMode">The render mode for the paging control (default is Standard).</param>
  /// <returns>An <see cref="IViewComponentResult"/> that renders the paging control.</returns>
  public IViewComponentResult Invoke(PagingSettings model, string propertyName, ViewModels.PagingControl.RenderModes renderMode = ViewModels.PagingControl.RenderModes.Standard)
  {
    ViewModels.PagingControl viewModel = new()
    {
      Results = model,
      PropertyName = propertyName ?? "PagingResult",
      RenderMode = renderMode
    };

    // Workaround for model binding issues with paging properties.
    // https://stackoverflow.com/questions/16816184/mvc-crazy-property-lose-its-value-does-html-hiddenfor-bug
    // https://stackoverflow.com/questions/594600/possible-bug-in-asp-net-mvc-with-form-values-being-replaced/30698787#30698787
    // https://newbedev.com/possible-bug-in-asp-net-mvc-with-form-values-being-replaced

    ModelState.Remove(viewModel.PropertyName + nameof(PagedResult<object>.CurrentPageIndex));
    ModelState.Remove(viewModel.PropertyName + nameof(PagedResult<object>.PageSize));

    return View("~/Shared/Controls/Views/PagingControl.cshtml", viewModel);
  }
}

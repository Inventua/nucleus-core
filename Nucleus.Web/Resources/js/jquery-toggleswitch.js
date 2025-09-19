/*! jquery-toggleswitch | Provides a toggle switch in place of a checkbox, part of Nucleus CMS.  (c) Inventua Pty Ltd.  www.nucleus-cms.com */
(function ($)
{
  jQuery.fn.ToggleSwitch = function (conf)
  {
    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      // initialize 
      let targetControl = jQuery(this);

      if (!targetControl.is('input[type=checkbox]')) return;

      // check to see if the toggleswitch is already initialized
      if (targetControl.next().is('input[type=range]')) return;

      let switchElement = jQuery('<input type="range" min="1" max="2" step="1"></input>');
      switchElement.addClass(targetControl.attr('class'));
      switchElement.prop('disabled', targetControl.prop('disabled'));
      targetControl.hide();
      switchElement.attr('value', targetControl.is(':checked') ? "2" : "1");
      switchElement.addClass(targetControl.is(':checked') ? "checked" : "");

      // handle clicks on the toggle control (range control)
      switchElement.off('.toggleswitch');
      switchElement.on('change.toggleswitch', function (event)
      {
        event.preventDefault();
        event.stopImmediatePropagation();
        targetControl = jQuery(this).prev();
        if (!(targetControl).is('input[type=checkbox]')) return;
        toggle(targetControl, jQuery(this));
      });

      // handle clicks on an associated label control, which generates a click on the
      // "real" check box
      targetControl.off('.toggleswitch');
      targetControl.on('change.toggleswitch', function (event)
      {
        // we must not call event.preventDefault() or event.stopImmediatePropagation()
        // because we do not want to prevent normal event propagation for label clicks.
        let toggleControl = jQuery(this).next();
        if (!(toggleControl).is('input[type=range]')) return;

        toggleControl.val(jQuery(this).is(':checked') ? '2' : '1');
        toggle(jQuery(this), toggleControl);
      });

      targetControl.after(switchElement);
    });
  }

  function toggle(targetControl, toggleswitchControl)
  {
    targetControl.prop('checked', toggleswitchControl.val() > 1);

    toggleswitchControl.toggleClass('checked', toggleswitchControl.val() > 1);
    //if (targetControl !== null)
    //{
    //	targetControl.trigger('change');
    //}
  }
})(jQuery);
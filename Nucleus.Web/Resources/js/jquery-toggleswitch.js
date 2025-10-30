/*! jquery-toggleswitch | Provides a toggle switch in place of a checkbox, part of Nucleus CMS.  (c) Inventua Pty Ltd.  www.nucleus-cms.com */
(function ($)
{
  jQuery.fn.ToggleSwitch = function (conf)
  {
    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      // initialize 
      let checkBoxControl = jQuery(this);

      if (!checkBoxControl.is('input[type=checkbox]')) return;

      // check to see if the toggleswitch is already initialized
      if (checkBoxControl.next().is('input[type=range]')) return;

      let switchElement = jQuery('<input type="range" min="1" max="2" step="1"></input>');
      switchElement
        .addClass(checkBoxControl.attr('class'))
        .prop('disabled', checkBoxControl.prop('disabled'))
        .attr('value', checkBoxControl.is(':checked') ? "2" : "1")
        .addClass(checkBoxControl.is(':checked') ? "checked" : "");

      checkBoxControl
        .hide()
        .after(switchElement);

      // handle clicks on the toggle control (range control)
      switchElement.off('change.toggleswitch');
      switchElement.on('change.toggleswitch', function (event)
      {
        event.preventDefault();
        event.stopImmediatePropagation();

        // trigger a change event. This is so that we can handle change events on the checkbox in extensions 
        // and elsewhere (change events are not be raised when we toggle the checkbox value with code)
        checkBoxControl.prop('checked', switchElement.val() == '2');
        checkBoxControl.trigger('change');
      });

      // handle clicks on an associated label control( which generates a click on the "real" check box) 
      // also handle the.trigger('change') line above, which is used so that both cases are handled by the same code
      checkBoxControl.off('change.toggleswitch');
      checkBoxControl.on('change.toggleswitch', function (event)
      {
        // we must not call event.preventDefault() or event.stopImmediatePropagation()
        // because we want other code to be able to handle change events for the checkbox control.
        switchElement.val(jQuery(this).is(':checked') ? '2' : '1');
        switchElement.toggleClass('checked', toggleswitchControl.val() == '2');        
      });
    });
  }
})(jQuery);
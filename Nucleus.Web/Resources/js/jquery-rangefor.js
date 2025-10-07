/*! jquery-rangefor | Support for the RangeFor html helper, part of Nucleus CMS.  (c) Inventua Pty Ltd.  www.nucleus-cms.com */
(function ($)
{
  jQuery.fn.RangeFor = function (conf)
  {
    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      // initialize 
      let rangeControl = jQuery(this).find('input[type=range]');
      let rangeTextBoxControl = jQuery(this).find('input[type=number]');
            
      // handle clicks on the range control (range control)
      rangeControl.off('.rangefor');
      rangeControl.on('change.rangefor', function (event)
      {
        jQuery(this).attr('title', rangeControl.val());
        rangeTextBoxControl.val(rangeControl.val());
      });

      // handle changes to the associated textbox
      rangeTextBoxControl.off('.rangefor');
      rangeTextBoxControl.on('change.rangefor', function (event)
      {
        rangeControl.val(jQuery(this).val());
        rangeTextBoxControl.val(rangeControl.val());
      });
    });
  }
})(jQuery);
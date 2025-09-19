/*! jquery-pagelist | Provides a page list expandable drop-down for admin pages in Nucleus CMS.  (c) Inventua Pty Ltd.  www.nucleus-cms.com */
(function ($)
{
  jQuery.fn.PageList = function (conf)
  {
    // allow clicks outside the control to close the page list
    jQuery(document).on('click', function (event)
    {
      jQuery('.nucleus-page-list ul').removeClass('show');

      jQuery('.nucleus-page-list').each(function (index, element)
      {
        let control = jQuery(element);
        if (control.is(event.target) || control.has(event.target).length !== 0)
        {
          let dropdownList = control.find('ul:first');

          // show the dropdown
          dropdownList.addClass('show');

          // set focus to the first item by default
          dropdownList.find('a:first')
            .trigger('focus');

          // if there is a selected item, set focus to that instead
          dropdownList.find('li.selected > a').first()
            .trigger('focus')
            [0]?.scrollIntoView();
        }
      });
    });

    // allow up arrow or page up to close page list
    jQuery(document).on('keydown', function (event)
    {
      if (event.which === 38 || event.which === 33)
      {
        jQuery('.nucleus-page-list ul').removeClass('show');
      }
    });


    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      // initialize 
      let control = jQuery(this);
      let buttons = control.find('.nucleus-page-list-selected, button');
      buttons.on('click', function (event)
      {
        jQuery(this).siblings('ul').addClass('show');

        // Bring the selected page into view
        window.setTimeout(function ()
        {
          let selectedPageItem = jQuery('.nucleus-page-list li.selected');
          if (selectedPageItem.length !== 0)
          {
            selectedPageItem[0].scrollIntoView({ block: "nearest", inline: "nearest" });
          }
        }, 100);

        event.preventDefault();
      });

      buttons.on('keydown', function (event)
      {
        // trigger click event when the user presses space or down arrow or page down
        if (event.which === 32 || event.which === 40 || event.which === 34)
        {
          jQuery(this.click());
          event.preventDefault();
				}
      });

      // we must use a jquery delegated event handler, because the list can expand (have more elements added)
      control.on('click', 'a', function (event)
      {
        event.preventDefault();
        event.stopPropagation();

        jQuery(event.currentTarget).parents('ul, ol').find('LI.selected').removeClass('selected');
        if (jQuery(event.currentTarget).is('li'))
        {
          jQuery(event.currentTarget).addClass('selected');
        }
        else
        {
          jQuery(event.currentTarget).parent('li').addClass('selected');
        }

        let pageListControl = jQuery(this).closest('.nucleus-page-list');

        pageListControl.find('input[type=hidden]')
          .val(jQuery(this).attr('data-id'))
          .trigger('change');

        pageListControl.find('.nucleus-page-list-selected')
          .html(jQuery(this).html());

        pageListControl.find('ul:first')
          .removeClass('show');
      });      
    });
  }
})(jQuery);
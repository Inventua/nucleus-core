jQuery(function ()
{
  jQuery('form').on('success', _initialize);
  _initialize();

  function _initialize()
  {
    jQuery('.nucleus-dataviewer-settings .copy-key').off('click.copy');
    jQuery('.nucleus-dataviewer-settings .copy-key').on('click.copy', function ()
    {
      var value = jQuery(this).attr('data-defaultheader');
      jQuery(this).parents('tr').find('.heading').val(value);
    });

    jQuery('.nucleus-dataviewer-settings .btn-delete-parameter').off('click.delete');
    jQuery('.nucleus-dataviewer-settings .btn-delete-parameter').on('click.delete', function ()
    {
      var thisRow = jQuery(this).parents('tr');
      isDeletedCtl = thisRow.find('.is-deleted');
      isDeletedCtl.val(true);

      thisRow.hide();
    });

    jQuery('.nucleus-dataviewer-settings .btn-delete-column').off('click.delete');
    jQuery('.nucleus-dataviewer-settings .btn-delete-column').on('click.delete', function ()
    {
      var thisRow = jQuery(this).parents('tr');
      isDeletedCtl = thisRow.find('.is-deleted');
      isDeletedCtl.val(true);

      thisRow.hide();
    });

    jQuery('.nucleus-dataviewer-settings .btn-delete-header').off('click.delete');
    jQuery('.nucleus-dataviewer-settings .btn-delete-header').on('click.delete', function ()
    {
      var thisRow = jQuery(this).parents('tr');
      isDeletedCtl = thisRow.find('.is-deleted');
      isDeletedCtl.val(true);

      thisRow.hide();
    });

    

    jQuery('.nucleus-dataviewer-settings .sort-move-up').off('click.sort');
    jQuery('.nucleus-dataviewer-settings .sort-move-up').on('click.sort', function (event)
    {
      var thisRow = jQuery(this).parents('tr');
      var thisSortOrder = thisRow.find('.sort-order');
      var thisSortOrderValue = parseInt(thisSortOrder.val());

      var otherRow = thisRow.prev();

      if (otherRow.length === 0) return;

      var otherSortOrder = otherRow.find('.sort-order');
      var otherSortOrderValue = parseInt(otherSortOrder.val());

      thisSortOrder.val(otherSortOrderValue);
      otherSortOrder.val(thisSortOrderValue);

      thisRow.insertBefore(otherRow);
    });

    jQuery('.nucleus-dataviewer-settings .sort-move-down').off('click.sort');
    jQuery('.nucleus-dataviewer-settings .sort-move-down').on('click.sort', function (event)
    {
      var thisRow = jQuery(this).parents('tr');
      var thisSortOrder = thisRow.find('.sort-order');
      var thisSortOrderValue = parseInt(thisSortOrder.val());

      var otherRow = thisRow.next();

      if (otherRow.length === 0) return;

      var otherSortOrder = otherRow.find('.sort-order');
      var otherSortOrderValue = parseInt(otherSortOrder.val());

      thisSortOrder.val(otherSortOrderValue);
      otherSortOrder.val(thisSortOrderValue);

      thisRow.insertAfter(otherRow);
    });
  }
});

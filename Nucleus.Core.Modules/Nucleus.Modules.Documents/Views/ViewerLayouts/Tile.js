jQuery(function () 
{
  // allow clicks outside the sort by dropdown to close it
  jQuery(document).on('click', function (event)
  {
    jQuery('.document-sort-list ul').removeClass('show');
  });

  jQuery(document).on('click', '.document-sort-list-selected', function (event)
  {
    jQuery(this).siblings('ul').addClass('show');
    event.stopPropagation();
    event.preventDefault();
  });
});
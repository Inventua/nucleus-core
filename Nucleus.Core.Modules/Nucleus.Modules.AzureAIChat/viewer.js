jQuery(function() {
  jQuery('.azure-ai-chat .btn-clear').on('click', function () 
  {
    jQuery(this).parents('.azure-ai-chat')
      .first()
      .find('.chat-answer')
      .html('');
  });

  // clickable links
  jQuery(document).off('click.ask');
  jQuery(document).on('click.ask', '[data-chat-ask], .conclusion LI, .chat-answer strong', ask);

  jQuery('.azure-ai-chat').on('success', function (target, data, url, event, status, request)
  {
    var newContent = jQuery(this).find('.next-answer');

    if (newContent.find('.alert-warning').length === 0)
    {
      jQuery(this).find('.chat-question')
        .val('')
        .focus();
    }

    // remove old history hidden inputs
    jQuery(this)
      .find('.chat-answer .history-question, .chat-answer .history-answer')
      .remove();

    jQuery(this).find('.chat-answer').prepend(newContent.children());
  });

  function ask()
  {
    jQuery('.chat-question').val(jQuery(this).text().trim());

    jQuery(this)
      .parents('.azure-ai-chat')
      .find('.btn-go')
      .click();
  }
});
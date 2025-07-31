(function ($)
{
  jQuery.fn.Recaptcha = function (conf)
  {
    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      let siteKey = jQuery(value).attr('data-verification-site-key');
      var badgeElement = jQuery(jQuery(value).attr('data-verification-badge-element-selector'));

      let clientId = grecaptcha.render(badgeElement[0],
        {
          'sitekey': siteKey,
          'badge': 'inline',
          'size': 'invisible'
        });

      jQuery(this).off('click.contactus');
      jQuery(this).on('click.contactus', function (event)
      {
        let verificationAction = jQuery(this).attr('data-verification-action');
        let form = jQuery(this).parents('form').first();
        let verificationTokenElement = jQuery(jQuery(this).attr('data-verification-token-element-selector'));
        let control = jQuery(this);

        event.preventDefault();

        grecaptcha.ready(function ()
        {
          control.prop('disabled', true);

          grecaptcha.execute(clientId, { action: verificationAction })
            .then(function (token)
            {
              verificationTokenElement.val(token);
              form.on('submit', Page.PostPartialContent);
              //form.trigger('submit');
              let submitEvent = new jQuery.Event("submit");
              submitEvent.originalEvent = event;
              submitEvent.originalEvent.submitter = control[0];

              form.trigger(submitEvent);
            });
        });
      });
    });
  }
})(jQuery);
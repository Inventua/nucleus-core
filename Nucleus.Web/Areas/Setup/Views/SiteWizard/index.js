var _progressHandle = -1;

jQuery(function ()
{
  initializeSetupWizard();
});

jQuery(Page).on('ready', function ()
{
  initializeSetupWizard();
});

function initializeSetupWizard()
{
  var wrapper = jQuery('.modal-header').first();
  var helpLink = jQuery('.nucleus-help-url').first();
  var modalHelpLink = wrapper.find('.btn-help').first();
  if (modalHelpLink.length !== 0)
  {
    if (helpLink.length !== 0)
    {
      modalHelpLink.attr('href', helpLink.attr('href'));
      modalHelpLink.removeClass('collapse');
      helpLink.remove();
    }
  }

  jQuery('form').off('keydown.sitewizard');
  jQuery('form').on('keydown.sitewizard', function (event)
  {
    if (event.key === 'Enter')
    {
      event.preventDefault();

      if (jQuery('#wizard-button-finish').is(':visible'))
      {
        jQuery('#wizard-button-finish').trigger('click');
      }

      return false;
    }
  });

  jQuery(Page).off('progress.sitewizard');
  jQuery(Page).on('progress.sitewizard', function ()
  {
    jQuery('.wizard-show-progress').addClass('show');
  });

  jQuery(Page).off('ready.sitewizard');
  jQuery(Page).on("ready.sitewizard", function ()
  {
    jQuery('.wizard-show-progress').removeClass('show');
  });

  jQuery('.site-template-list-group-item').off('click.sitewizard');
  jQuery('.site-template-list-group-item').on('click.sitewizard', function (event)
  {
    jQuery('#site-template-select').val(jQuery(this).attr('data-select'));

    jQuery('.site-template-list-group-item').removeClass('active');
    jQuery(this).addClass('active');
  });

  jQuery('#site-template-select').off('change.sitewizard');
  jQuery('#site-template-select').on('change.sitewizard', function (event)
  {
    jQuery('.site-template-list-group-item').removeClass('active');
    jQuery('.site-template-list-group-item[data-select="' + jQuery(this).val() + '"]').addClass('active');
  });

  jQuery('button[data-bs-toggle="tab"][data-bs-target="#site-install"]').on('shown.bs.tab', function (event)
  {
    // refresh the extensions display if the user navigates from the file systems tab to the extensions tab
    if (jQuery(event.relatedTarget).attr('data-bs-target') === "#site-filesystem")
    {
      jQuery('#refresh-extensions').trigger('click');
    }
  });
  jQuery('button[data-bs-toggle="tab"][data-bs-target="#user-settings"]').on('shown.bs.tab', function (event)
  {
    jQuery('#wizard-button-next').removeClass('show');
    jQuery('#wizard-button-finish').addClass('show');
  });

  jQuery('button[data-bs-toggle="tab"]:not([data-bs-target="#user-settings"])').on('shown.bs.tab', function (event)
  {
    jQuery('#wizard-button-next').addClass('show');
    jQuery('#wizard-button-finish').removeClass('show');
  });

  jQuery('button[data-bs-toggle="tab"][data-bs-target="#site-preflight"]').on('shown.bs.tab', function (event)
  {
    jQuery('#wizard-button-back').removeClass('show');
  });

  jQuery('button[data-bs-toggle="tab"]:not([data-bs-target="#site-preflight"])').on('shown.bs.tab', function (event)
  {
    jQuery('#wizard-button-back').addClass('show');
  });

  jQuery(document).off('click.sitewizard');
  jQuery(document).on('click.sitewizard', '.copy-connection-string', function ()
  {
    Page.CopyToClipboard(jQuery('#DatabaseConnectionString'));
    return false;
  });

  jQuery('#site-wizard').modal('show');

  jQuery('#wizard-button-back, #wizard-button-next').off('click.sitewizard');
  jQuery('#wizard-button-back, #wizard-button-next').on('click.sitewizard', navigateTab);

  jQuery('form').on("error", function ()
  {
    if (_progressHandle !== -1)
    {
      window.clearTimeout(_progressHandle);
    }
    jQuery('.wizard-progress').removeClass('show');
  });

  jQuery('#wizard-button-finish').on('click.sitewizard', function ()
  {
    if (form[0].checkValidity())
    {
      _progressHandle = window.setTimeout(function ()
      {
        jQuery('.wizard-progress').addClass('show');
      }, 2000);
    }
  });
  Page.EnableEnhancedToolTips(true);
}

function navigateTab(e)
{
  e.preventDefault();

  var clickedButton = jQuery(e.currentTarget);
  var currentTab = jQuery('.nav-item').has('.active');
  var newTab;

  if (clickedButton.is('#wizard-button-back'))
  {
    newTab = currentTab.prev();
  }
  else
  {
    newTab = currentTab.next();
  }

  newTab.find('.nav-link').tab('show');
}

function WaitForRestart()
{
  if (jQuery('#site-wizard-restarting').length === 0) return;

  jQuery('#site-wizard').modal('show');
  window.setTimeout(TestSiteStarted, 4000);
}

function TestSiteStarted()
{
  var healthCheckEndpoint = jQuery('#site-wizard-restarting').attr('data-healthcheckendpoint');
  jQuery.ajax({
    url: document.baseURI + healthCheckEndpoint,
    async: true,
    method: 'GET',
    success: function (data, status, request)
    {
      jQuery('.wizard-restarting').removeClass('show');
      jQuery('.wizard-restarted').addClass('show');
    },
    error: function (request, status, message)
    {
      window.setTimeout(TestSiteStarted, 2000);
    }
  })
}

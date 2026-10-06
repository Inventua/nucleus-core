jQuery(Page).on("ready.admin", _handleContentLoaded);

// initialize popup after initial iframe load
jQuery(_initializePopup);

function _handleContentLoaded(e, args) {
  // initialize popup after partial content update. this is triggered by the ready.admin event which is fired by nucleus-shared.js after 
  // the content of the iframe has been updated.
  if (args.data !== '') {
    _initializePopup();
  }
}

function _initializePopup() {
  // If the content contains a heading caption, and we are in an iframe, set the iframe title to its content.  If the content 
  // contains a help link, set the iframe data-helpurl atrribute to it's href attribute.  nucleus-shared.InitializePopupDialog() uses
  // these values to set the modal's caption and help button link.
  if (window.frameElement) {
    var heading = jQuery('.nucleus-modal-caption').first();
    if (heading.length !== 0) {
      jQuery(window.frameElement).attr('title', heading.html());
      heading.remove();
    }

    var helpLink = jQuery('.nucleus-help-url').first();
    if (helpLink.length !== 0) {
      jQuery(window.frameElement).attr('data-helpurl', helpLink.attr('href'));
      helpLink.remove();
    }
  }

  // Set the target of forms to form.parent() if data-target is not already specifed for the form.
  jQuery('form').each(function (index, element) {
    element = jQuery(element);

    if (typeof (element.attr('data-target')) === 'undefined' || element.attr('data-target') === '') {
      element.attr('data-target', 'form.parent()');
    }
  });

  // Show the modal which contains the popup editor iframe
  if (window.frameElement) {
    window.parent.document.dispatchEvent(new CustomEvent('InitializePopupDialog', { detail: { element: window.frameElement } }));
  }
}
(function ($)
{
  jQuery.fn.HtmlEditor = function (conf)
  {    
    // For every element passed to the plug-in
    return this.each(function (index, value)
    {
      var isAdminMode = conf == null || typeof (conf.isAdminMode) === 'undefined' ? false : conf.isAdminMode;
      var plugins;
      var toolbar;
      var external_plugins;
      var styles;
      var formats;

      if (isAdminMode)
      {
        plugins = 'autolink link lists table flexbox'
        toolbar = 'code_monaco | undo redo | styles | table | flexbox | bold italic strikethrough | spacing_borders | link pages unlink | images | alignleft aligncenter alignright | bullist numlist | hr | removeformat';
        external_plugins = {
          pages: '../Nucleus/tinymce.pages.min.js',
          images: '../Nucleus/tinymce.images.min.js',
          code_monaco: '../Nucleus/tinymce.code.min.js',
          flexbox: '../Nucleus/tinymce.flexbox.min.js',
          spacing_borders: '../Nucleus/tinymce.spacing-borders.min.js'
        };
      }
      else
      {
        plugins = 'autolink link lists'
        toolbar = 'code | undo redo | styles | bold italic strikethrough | alignleft aligncenter alignright | bullist numlist | hr | removeformat';
        external_plugins = {};
      }           

      // make the <mark> element available to styles & set css classes for alignments
      formats =
      {
        mark: { inline: 'mark' },
        alignleft: { selector: 'p,h1,h2,h3,h4,h5,h6,td,th,div,ul,ol,li,table,audio,video', classes: 'text-start' },
        aligncenter: { selector: 'p,h1,h2,h3,h4,h5,h6,td,th,div,ul,ol,li,table,audio,video', classes: 'text-center' },
        alignright: { selector: 'p,h1,h2,h3,h4,h5,h6,td,th,div,ul,ol,li,table,audio,video', classes: 'text-end' }
      };

      // define which styles can be selected
      styles = [
        { title: 'Format', selector: '*' },     // this is a trick to make the toolbar label always say "format".  TinyMCE default bahavior is to display the format of the selection.
        { title: 'Heading 1', format: 'h1' },
        { title: 'Heading 2', format: 'h2' },
        { title: 'Heading 3', format: 'h3' },
        { title: 'Heading 4', format: 'h4' },
        { title: 'Heading 5', format: 'h5' },
        { title: 'Heading 6', format: 'h6' },
        { title: 'Pre', format: 'pre' },
        { title: 'Code', format: 'code' },
        { title: 'Mark', format: 'mark' }        
      ];

      // Prevent Bootstrap dialog from blocking focusin.  https://www.tiny.cloud/docs/integrations/bootstrap/
      document.addEventListener('focusin', (e) =>
      {
        if (e.target.closest(".tox-tinymce-aux, .moxman-window, .tam-assetmanager-root") !== null)
        {
          e.stopImmediatePropagation();
        }
      });

      if (tinymce.activeEditor !== null && !document.body.contains(tinymce.activeEditor.getElement()))
      {
        tinymce.EditorManager.remove();
      }

      var theme = Page.GetCookie('nucleus_control_panel_theme');

      var styleSheets = jQuery('link[rel="stylesheet"][href]').map(function () { return new URL(jQuery(this).attr('href'), document.baseURI).href });
      styleSheets.push(theme === 'dark' ? "dark" : "default");

      var htmlEditor = tinymce.init({
        license_key: 'gpl',
        target: value,
        document_base_url: document.baseURI,
        convert_urls: false,
        height: '100%',
        skin: theme === 'dark' ? "tinymce-5-dark" : "tinymce-5",
        content_css: styleSheets.toArray(),
        plugins: plugins,
        menubar: false,
        toolbar: toolbar,
        statusbar: false,
        contextmenu: false,
        setup: function (editor)
        {
          editor.on('GetContent', function (e) { jQuery(editor.targetElm).val(e.content); })
          editor.on('change', function (e) { jQuery(editor.targetElm).val(editor.getBody().innerHTML); })
        },
        paste_block_drop: false,
        paste_data_images: true,
        paste_as_text: true,
        external_plugins: external_plugins,
        style_formats: styles,
        formats: formats,

        table_toolbar: 'tabledelete | tableinsertrowbefore tableinsertrowafter tabledeleterow | tableinsertcolbefore tableinsertcolafter tabledeletecol',
        
        table_default_attributes: { 'class': 'table' },
        table_default_styles: {},
        object_resizing: false
      });
    });
  }
})(jQuery);
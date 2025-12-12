/*! tinymce.images | Nucleus "insert image" plugin for TinyMCE | (c) Inventua Pty Ltd.  www.nucleus-cms.com */
tinymce.util.Tools.resolve("tinymce.PluginManager").add("images", function (editor, url)
{
  var getSelectedImageFileId = function ()
  {
    var PREFIX = '/files/';
    var selectedNode = editor.selection.getNode();
    if (selectedNode && selectedNode.tagName === 'IMG')
    {
      var url = new URL(selectedNode.src);
      if (url.pathname.startsWith(PREFIX))
      {
        return url.pathname.substring(PREFIX.length);
      }
    }
    else
    {
      // No image is currently selected
      return null;
    }
  }

	var buildInsertImageModal = function (targetSelector)
	{
    var url = document.baseURI + 'User/FileSelector/Index?pattern=(.gif)|(.png)|(.jpg)|(.jpeg)|(.bmp)|(.webp)|(.svg)&showSelectAnother=true&applicationAbsoluteUrl=false&noFilesMessage=(no image files)&showImagePreview=true&showUpload=true&uploadFilter=image/*';
    var selectedImageFileId = getSelectedImageFileId();
    if (selectedImageFileId != null)
    {
      url += '&encodedFileId=' + selectedImageFileId;
    }

		jQuery.ajax({
      url: url,
      async: true,
			method: 'GET',
			success: function (data, status, request)
			{
				jQuery(targetSelector).html(data);
			}
		});

		var form = jQuery('.nucleus-fileselectorform');
		form.attr('data-target', targetSelector);
    form.attr('action', url);
    form.attr('enctype', 'multipart/form-data');
		form.attr('method', 'POST');
	};

	var openDialog = function ()
  {
    var title = 'Insert Image';
    var buttonCaption = 'Insert Image';

    if (getSelectedImageFileId() != null)
    {
      title = 'Image';
      buttonCaption = 'Change Image';
    }
		editor.windowManager.open({
			title: title,
			size: "medium",
			body: {
				type: "panel",
				items: [
					{
						type: 'htmlpanel',
						html: '<form class="nucleus-fileselectorform"><div class="nucleus-flex-fields nucleus-fileselector"></div></form>'
          },
          {
            type: 'input',
            name: 'caption', 
            inputMode: 'text',
            label: 'Caption', 
            placeholder: 'enter a caption for your image',
            maximized: false 
          }
        ]
			},
			buttons: [
				{
          type: "submit", name: "save", text: buttonCaption, primary: true
				},
				{
					type: "cancel", name: "cancel", text: "Cancel"
				}
			],
			initialData: {},
			onSubmit: function (api)
			{
        var imgSrc = jQuery('.file-link').html();
        var innerContent = '<img class="img-fluid" alt="' + api.getData().caption + '" src="' + imgSrc + '"/>';
        var content = '';
        if (api.getData().caption !== '')
        {
          content = '<div><figure>' + innerContent + '<figcaption>' + api.getData().caption + '</figcaption></figure></div>';
        }
        else
        {
          content = '<div>' + innerContent + '</div>';
        }
				editor.insertContent(content);
				api.close();
			}
		})

		buildInsertImageModal('.nucleus-fileselector');
	};

	/* Add a button that opens a window */
	editor.ui.registry.addButton('images', {
		tooltip: 'Insert/edit Image',
		icon: 'image',
		onAction: function ()
		{
			/* Open window */
			openDialog();
		}
	});

	return {
		getMetadata: function ()
		{
			return {
				name: 'Insert/edit Image'
			};
		}
	};
});

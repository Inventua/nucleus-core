/*! tinymce.flexbox | Flexbox plugin for TinyMCE | www.nucleus-cms.com */
/*! this code is (mostly) AI generated. No copyright asserted. */
tinymce.util.Tools.resolve("tinymce.PluginManager").add('flexbox', function (editor)
{
  function buildPickerHtml()
  {
    let html = '<div class="flexbox-picker">';
    for (let r = 1; r <= 10; r++)
    {
      for (let c = 1; c <= 10; c++)
      {
        html += `<div data-row="${r}" data-col="${c}"></div>`;
      }
    }
    html += `</div><div class="mt-2 text-center"><strong id="size-label">0 × 0</strong></div>`;
    return html;
  }

  editor.ui.registry.addButton('flexbox', {
    icon: 'table-classes',
    tooltip: 'Insert Flexbox Grid',
    onAction: function ()
    {
      const pickerHtml = buildPickerHtml();
      const win = editor.windowManager.open({
        title: 'Select Grid Size',
        body: { type: 'panel', items: [{ type: 'htmlpanel', html: pickerHtml }] },
        buttons: [{ type: 'cancel', text: 'Cancel' }],
      });

      const picker = document.querySelector('.flexbox-picker');
      const label = document.getElementById('size-label');

      picker.addEventListener('mouseover', function (e)
      {
        if (e.target.dataset.row)
        {
          const rows = parseInt(e.target.dataset.row);
          const cols = parseInt(e.target.dataset.col);
          highlightCells(rows, cols);
          label.textContent = `${cols} × ${rows}`;
        }
      });

      // mousedown instead of click so it fires instantly
      picker.addEventListener('mousedown', function (e)
      {
        if (e.target.dataset.row)
        {
          const rows = parseInt(e.target.dataset.row);
          const cols = parseInt(e.target.dataset.col);
          insertGrid(rows, cols);
          win.close();
        }
      });

      function highlightCells(rows, cols)
      {
        picker.querySelectorAll('div').forEach(cell =>
        {
          const r = parseInt(cell.dataset.row);
          const c = parseInt(cell.dataset.col);
          if (r <= rows && c <= cols)
          {
            cell.classList.add('active');
          } else
          {
            cell.classList.remove('active');
          }
        });
      }
    }
  });

  function insertGrid(rows, cols)
  {
    const colWidth = Math.floor(12 / cols);
    let html = `<div class="d-flex flex-wrap">`;
    for (let r = 0; r < rows; r++)
    {
      for (let c = 0; c < cols; c++)
      {
        html += `
          <div class="col-${colWidth} p-1">
            <div class="">
              ${r * cols + c + 1}
            </div>
          </div>`;
      }
    }
    html += `</div>`;
    editor.insertContent(html);
  }
});
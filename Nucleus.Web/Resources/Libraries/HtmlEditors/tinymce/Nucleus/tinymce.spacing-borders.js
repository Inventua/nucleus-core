/*! tinymce.spacing-borders | Bootstrap borders/padding/spacing plugin for TinyMCE | www.nucleus-cms.com */
/*! this code is (mostly) AI generated. No copyright asserted. */
tinymce.PluginManager.add('spacing_borders', function (editor, url)
{
  // Generate spacing options (padding/margin)
  function generateSpacingOptions(type)
  {
    const directions = [
      { prefix: type, label: 'All sides' },
      { prefix: type + 't', label: 'Top' },
      { prefix: type + 'b', label: 'Bottom' },
      { prefix: type + 's', label: 'Start (left)' },
      { prefix: type + 'e', label: 'End (right)' },
      { prefix: type + 'x', label: 'X-axis' },
      { prefix: type + 'y', label: 'Y-axis' }
    ];
    const sizes = type === 'm' ? [0, 1, 2, 3, 4, 5, 'auto'] : [0, 1, 2, 3, 4, 5];

    let options = [];
    directions.forEach(dir =>
    {
      sizes.forEach(size =>
      {
        options.push({
          text: `${dir.label} ${size} (${dir.prefix}-${size})`,
          value: `${dir.prefix}-${size}`
        });
      });
    });
    return options;
  }

  const paddings = generateSpacingOptions('p');
  const margins = generateSpacingOptions('m');

  // Border options
  const borders = [
    { text: 'Border (all)', value: 'border' },
    { text: 'No border', value: 'border-0' },
    { text: 'Top border', value: 'border-top' },
    { text: 'Bottom border', value: 'border-bottom' },
    { text: 'Start border', value: 'border-start' },
    { text: 'End border', value: 'border-end' }
  ];

  // Border colors
  const borderColors = [
    'primary', 'secondary', 'success', 'danger', 'warning',
    'info', 'light', 'dark', 'white'
  ].map(color => ({
    text: `Border ${color}`,
    value: `border-${color}`
  }));

  // Rounded options
  const rounded = [
    { text: 'Rounded', value: 'rounded' },
    { text: 'No rounding', value: 'rounded-0' },
    { text: 'Small rounded (1)', value: 'rounded-1' },
    { text: 'Medium rounded (2)', value: 'rounded-2' },
    { text: 'Large rounded (3)', value: 'rounded-3' },
    { text: 'Circle', value: 'rounded-circle' },
    { text: 'Pill', value: 'rounded-pill' },
    { text: 'Top only', value: 'rounded-top' },
    { text: 'Bottom only', value: 'rounded-bottom' },
    { text: 'Start only', value: 'rounded-start' },
    { text: 'End only', value: 'rounded-end' }
  ];

  // Utility functions
  function cleanClasses(node, regex)
  {
    const existing = node.className || "";
    node.className = existing.replace(regex, "").trim();
  }

  function applyClass(node, value, regex)
  {
    if (!node) return;
    cleanClasses(node, regex);
    editor.dom.addClass(node, value);
  }

  // Menu button
  editor.ui.registry.addMenuButton('spacing_borders', {
    tooltip: 'Set Padding, Margin, Border',
    icon: 'table-cell-select-all',
    fetch: function (callback)
    {
      const items = [
        {
          type: 'nestedmenuitem',
          text: 'Padding',
          getSubmenuItems: () =>
            paddings.map(p => ({
              type: 'menuitem',
              text: p.text,
              onAction: () => applyClass(
                editor.selection.getNode(),
                p.value,
                /\b(p|pt|pb|ps|pe|px|py)-[0-5]\b/g
              )
            }))
        },
        {
          type: 'nestedmenuitem',
          text: 'Margin',
          getSubmenuItems: () =>
            margins.map(m => ({
              type: 'menuitem',
              text: m.text,
              onAction: () => applyClass(
                editor.selection.getNode(),
                m.value,
                /\b(m|mt|mb|ms|me|mx|my)-(?:[0-5]|auto)\b/g
              )
            }))
        },
        {
          type: 'nestedmenuitem',
          text: 'Border',
          getSubmenuItems: () => [
            {
              type: 'nestedmenuitem',
              text: 'Width & Sides',
              getSubmenuItems: () =>
                borders.map(b => ({
                  type: 'menuitem',
                  text: b.text,
                  onAction: () => applyClass(
                    editor.selection.getNode(),
                    b.value,
                    /\bborder(-[a-z]+)?\b/g
                  )
                }))
            },
            {
              type: 'nestedmenuitem',
              text: 'Colors',
              getSubmenuItems: () =>
                borderColors.map(c => ({
                  type: 'menuitem',
                  text: c.text,
                  onAction: () => applyClass(
                    editor.selection.getNode(),
                    c.value,
                    /\bborder-(primary|secondary|success|danger|warning|info|light|dark|white)\b/g
                  )
                }))
            },
            {
              type: 'nestedmenuitem',
              text: 'Rounded',
              getSubmenuItems: () =>
                rounded.map(r => ({
                  type: 'menuitem',
                  text: r.text,
                  onAction: () => applyClass(
                    editor.selection.getNode(),
                    r.value,
                    /\brounded(-[0-3]|-circle|-pill|-top|-bottom|-start|-end)?\b/g
                  )
                }))
            }
          ]
        }
      ];
      callback(items);
    }
  });

  return {
    getMetadata: function ()
    {
      return {
        name: 'Spacing & Borders Plugin',
        url: 'https://getbootstrap.com/docs/5.0/utilities/'
      };
    }
  };
});

mergeInto(LibraryManager.library, {
  // The page's safe-area inset on one side, in CSS pixels: 0 top, 1 right, 2 bottom, 3 left.
  // These are the edges a notch, rounded corners or the home indicator cover.
  GetSafeAreaInset: function (side) {
    var probe = document.getElementById('unity-safe-area');
    if (!probe) {
      probe = document.createElement('div');
      probe.id = 'unity-safe-area';
      probe.style.cssText = 'position:fixed;top:0;left:0;width:0;height:0;visibility:hidden;pointer-events:none;' +
        'padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)';
      document.body.appendChild(probe);
    }
    var style = getComputedStyle(probe);
    return parseFloat([style.paddingTop, style.paddingRight, style.paddingBottom, style.paddingLeft][side]) || 0;
  }
});

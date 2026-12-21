mergeInto(LibraryManager.library, {
  // The ratio Unity uses to size its canvas: the page's capped value if it sets one.
  GetPageDevicePixelRatio: function () {
    return Module.devicePixelRatio || window.devicePixelRatio || 1;
  }
});

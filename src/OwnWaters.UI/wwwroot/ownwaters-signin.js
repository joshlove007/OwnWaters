// The sign-in frame (SignIn/SignInFrame.razor): the System / Light / Dark row. The choice goes in the app's own theme
// cookie, named by data-ow-theme-cookie on the page; System deletes it. The browser's <meta name="theme-color"> follows:
// one tag for a choice, a light and a dark one for System (as ThemeColor.razor writes them). From HomePort's signin.js;
// the rest of that file (password field, single sign-on redirects) stays with the sign-in pages.
(function () {
  var page = document.querySelector('.ow-signin-page');
  var cookie = page && page.getAttribute('data-ow-theme-cookie');
  if (!page || !cookie || !/^[A-Za-z0-9_-]+$/.test(cookie)) {
    return;
  }

  function setThemeColor(choice) {
    var colors = { light: '#ffffff', dark: '#0b1220' };
    document.querySelectorAll('meta[name="theme-color"]').forEach(function (meta) {
      meta.parentNode.removeChild(meta);
    });
    function add(content, media) {
      var meta = document.createElement('meta');
      meta.name = 'theme-color';
      meta.content = content;
      if (media) {
        meta.media = media;
      }
      document.head.appendChild(meta);
    }
    if (choice === 'light' || choice === 'dark') {
      add(colors[choice]);
    } else {
      add(colors.light, '(prefers-color-scheme: light)');
      add(colors.dark, '(prefers-color-scheme: dark)');
    }
  }

  var buttons = document.querySelectorAll('[data-ow-theme]');
  buttons.forEach(function (button) {
    button.addEventListener('click', function () {
      var choice = button.getAttribute('data-ow-theme');
      var secure = window.location.protocol === 'https:' ? '; secure' : '';
      if (choice === 'light' || choice === 'dark') {
        page.setAttribute('data-theme', choice);
        document.cookie = cookie + '=' + choice + '; path=/; max-age=31536000; samesite=lax' + secure;
      } else {
        page.removeAttribute('data-theme');
        document.cookie = cookie + '=; path=/; max-age=0; samesite=lax' + secure;
      }
      setThemeColor(choice);

      buttons.forEach(function (other) {
        other.setAttribute('aria-pressed', other === button ? 'true' : 'false');
      });
    });
  });
})();

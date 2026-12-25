// Matomo page tracking. Site 1 is biglernet.com, so other hosts (local, test) stay out of it.
if (['biglernet.com', 'www.biglernet.com'].includes(window.location.hostname)) {
    var _paq = window._paq = window._paq || [];
    _paq.push(['trackPageView']);
    _paq.push(['enableLinkTracking']);
    (function() {
        var u = 'https://analytics.biglernet.com/';
        _paq.push(['setTrackerUrl', u + 'matomo.php']);
        _paq.push(['setSiteId', 1]);
        var d = document, g = d.createElement('script'), s = d.getElementsByTagName('script')[0];
        g.async = true;
        g.src = u + 'matomo.js';
        s.parentNode.insertBefore(g, s);
    })();
}

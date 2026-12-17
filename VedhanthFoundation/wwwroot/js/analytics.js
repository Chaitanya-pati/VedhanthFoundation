(function () {
    "use strict";

    if (typeof window.gtag !== "function" || !window.vjfAnalytics) return;

    function send(name, params) {
        if (window.vjfAnalytics.requireConsent) {
            try {
                if (window.localStorage.getItem("vjf-analytics-consent") !== "granted") return;
            } catch (e) {
                return;
            }
        }
        window.gtag("event", name, params || {});
    }

    function safePath(path) {
        return (path || "").split("?")[0].split("#")[0] || "/";
    }

    document.addEventListener("click", function (event) {
        var link = event.target && event.target.closest ? event.target.closest("a[href]") : null;
        if (!link) return;

        var href = link.getAttribute("href") || "";
        var path = safePath(href);
        var params = { link_path: path };

        if (path.indexOf("/donate") === 0 && path !== "/donate/thanks") {
            send("donate_click", params);
        } else if (path.indexOf("/campaigns/") === 0) {
            send("campaign_select", params);
        } else if (href.indexOf("tel:") === 0) {
            send("phone_click", params);
        } else if (href.indexOf("mailto:") === 0) {
            send("email_click", params);
        } else if (path === "/volunteer" || path.indexOf("/volunteer/") === 0) {
            send("volunteer_intent", params);
        } else if (path === "/request-help" || path.indexOf("/request-help/") === 0) {
            send("help_request_intent", params);
        } else if (window.vjfAnalytics.trackOutbound && /^https?:\/\//i.test(href)) {
            try {
                var target = new URL(href, window.location.origin);
                if (target.origin !== window.location.origin) {
                    send("outbound_click", { link_domain: target.hostname, link_path: target.pathname });
                }
            } catch (e) { }
        }
    });

    var pathname = safePath(window.location.pathname);
    if (pathname === "/donate/thanks") {
        send("donation_thanks_view");
    } else if (pathname === "/volunteer/thanks") {
        send("volunteer_thanks_view");
    } else if (pathname === "/request-help/received") {
        send("help_request_received");
    }
})();

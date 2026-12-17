# Bing Webmaster Tools Setup Guide

## Steps

1. Deploy production with `Seo:SiteUrl` configured.
2. Sign in at https://www.bing.com/webmasters (owner action).
3. Add the site; import from Google Search Console if available or verify by XML file/meta tag/DNS.
4. For HTML meta verification, set configuration key `Seo:BingSiteVerification` (rendered as `<meta name="msvalidate.01" content="..." />`). No code change is needed.
5. Submit `https://<production-domain>/sitemap.xml`.
6. Check Site Scan / SEO Reports and URL Inspection for homepage, `/donate`, `/volunteer` and a service detail page.
7. Keep Bing Places listing aligned with Google Business Profile NAP.

## IndexNow (optional)

IndexNow lets the owner notify Bing/Yandex and participating engines about changed URLs. Code support is ready but opt-in:

- Set `Seo:IndexNowKey` to a random 8–128 character key (letters, digits, hyphens).
- The site serves the key verification file at `https://<production-domain>/{key}.txt`.
- Submit URLs by POSTing JSON (`host`, `key`, `keyLocation`, `urlList`) to `https://api.indexnow.org/indexnow` from the owner's tooling after meaningful content changes.
- Do not submit admin, tracking, confirmation or private URLs.
- Never expose the key in public source repositories or logs beyond the intended key file.

## Notes

- Non-production environments are already protected with `noindex` and `Disallow: /`.
- Verify sitemap status in Bing Webmaster Tools after submission; no automated submission is performed by the application.

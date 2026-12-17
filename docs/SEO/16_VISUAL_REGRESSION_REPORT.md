# Visual Regression Report

## Changes reviewed for visual impact

This SEO work changes metadata, robots/canonical handling, JSON-LD serialization, configuration, analytics script loading and documentation. It does **not** change visible layout, copy, colors, navigation, forms or admin screens.

- `_Layout.cshtml`: head metadata only (verification tags conditional, hreflang removal, robots override), analytics partial inserted after footer (renders nothing unless analytics configured).
- `_Analytics.cshtml`: emits scripts only; no visible DOM.
- `analytics.js`: event listeners only; no visual elements, popups or banners.
- `SeoController`, `SiteSeoService`, `SeoIndexPolicy`: server-side metadata/crawl responses only.
- Sitemap additions (existing static pages) and llms/IndexNow routes: no UI.

## Baseline comparison

A live pre-change page capture and post-change screenshot comparison at phone (390px) and desktop (1280px) widths were **not performed** because no running pre-change baseline was captured in this task. There is no intentional visual diff to expect from the changed files.

## Recommended verification before release

1. Deploy a preview with demo content enabled.
2. Capture homepage, `/our-work`, `/campaigns`, `/donate`, `/contact` at 390px and 1280px.
3. Compare against the pre-release build for layout, overflow, clipping, contrast and mobile menu.
4. Confirm analytics disabled leaves no network requests to Google domains.
5. Confirm `view-source` shows one canonical, one title/description, no hreflang, correct robots, and JSON-LD script blocks.

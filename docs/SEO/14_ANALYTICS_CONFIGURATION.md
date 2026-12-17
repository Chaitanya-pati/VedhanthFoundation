# Analytics Configuration Guide

Configuration-driven, privacy-conscious measurement is implemented in `_Analytics.cshtml`, `wwwroot/js/analytics.js`, `AnalyticsOptions` and CSP allowances in `Program.cs`. Analytics is **off by default** and loads nothing until an ID is configured.

## Configuration

```json
"Analytics": {
  "Enabled": true,
  "Ga4MeasurementId": "G-XXXXXXXXXX",
  "GtmContainerId": "",
  "RequireConsent": true,
  "TrackOutboundLinks": true
}
```

- Provide either `Ga4MeasurementId` or `GtmContainerId` (both valid formats only; invalid values are ignored).
- Set `RequireConsent: true` if consent is required in the operating jurisdiction. The script sets Google consent mode default to `denied`, does not load Google scripts until localStorage key `vjf-analytics-consent` equals `granted`, and exposes `window.vjfSetAnalyticsConsent(true/false)` for your consent banner/control to call. No intrusive popup was added.
- `RequireConsent: false` loads analytics immediately after page load.
- IP anonymization is requested for GA4 (`anonymize_ip: true`).

## Events (privacy-safe, no PII)

| Event | Trigger | Parameters |
|---|---|---|
| `donate_click` | Click link to `/donate` (not confirmation) | `link_path` |
| `campaign_select` | Click link under `/campaigns/...` | `link_path` |
| `phone_click` | Click `tel:` link | `link_path` |
| `email_click` | Click `mailto:` link | `link_path` |
| `volunteer_intent` | Click `/volunteer` link | `link_path` |
| `help_request_intent` | Click `/request-help` link | `link_path` |
| `outbound_click` | Click external http(s) link (when `TrackOutboundLinks=true`) | `link_domain`, `link_path` |
| `donation_thanks_view` | View `/donate/thanks` | none |
| `volunteer_thanks_view` | View `/volunteer/thanks` | none |
| `help_request_received` | View `/request-help/received` | none |

No form field values, names, phone numbers, emails, donation amounts, query strings or message contents are sent.

## Owner setup steps

1. Create GA4 property (https://analytics.google.com/) and/or GTM container (https://tagmanager.google.com/).
2. Copy the `G-...` measurement ID and/or `GTM-...` container ID into the configuration/environment for production.
3. Set `Analytics:Enabled` to `true`.
4. Decide `RequireConsent` based on legal advice; if true, connect your consent mechanism to `window.vjfSetAnalyticsConsent`.
5. Redeploy; confirm the CSP includes only the needed Google origins (added automatically when configured).
6. In GA4 mark conversion events (`donation_thanks_view`, `volunteer_thanks_view`, `help_request_received`) as key events.
7. Verify realtime/debug view with a test page; do not place personal data in URLs or event parameters.

## Security

- IDs are validated against `^G-[A-Z0-9]{4,24}$` / `^GTM-[A-Z0-9]{4,24}$` before embedding.
- Inline analytics bootstrap uses the existing CSP nonce; no `unsafe-inline` script relaxation was added.

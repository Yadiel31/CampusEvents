# CEMS recording checklist

Use this as an outline, not a script. Only record after the deployed site and both workflows pass. Use fictional demo users and never show secrets.

## Demo (5–7 minutes)
- Show clone, restore, build and tests; show a passing CI job and a successful deployment job.
- On the deployed URL, demonstrate UC-001 through UC-008 in order. Show capacity changing after registration and after cancellation.
- Check that the exported audio and screen are clear.

## Code walkthrough (10–15 minutes)
- Keep the IDE/browser legible and your face visible as picture-in-picture. Explain in your own words.
- Successful registration: trace POST, routing, Identity, anti-forgery, controller, eligibility and capacity checks, transaction, persistence and updated count.
- Duplicate: show the rejected request and unchanged count, then show the application check and database uniqueness rule.
- Organizer access: show the role and owner filters and explain why a different organizer's unpublished event returns 404 without exposing its details.
- For each video, verify corrected captions and that a signed-out viewer can open the link. No uploads or submissions until approved.

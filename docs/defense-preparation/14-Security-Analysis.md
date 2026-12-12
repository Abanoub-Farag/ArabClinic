# Security Analysis

## Confirmed protections

- **Passwords:** Identity creates salted hashes; code never persists plaintext. Policy: 8+, uppercase, digit; lockout after five failures.
- **Cookies:** Identity encrypted/authenticated cookie, sliding expiration, login/access-denied paths; persistent Data Protection keys are supported. Security stamps are checked every minute.
- **Authorization:** role attributes plus ownership in appointments, invoices, patients and records. IDs alone do not grant access in those flows.
- **CSRF:** state-changing MVC forms use antiforgery. Webhook intentionally opts out and substitutes provider HMAC.
- **SQL injection:** EF LINQ/parameters are used; no raw SQL was found in application flows.
- **XSS:** Razor encodes output by default; notification email message is HTML-encoded. Stored rich HTML is not an intended feature.
- **Input:** ViewModel annotations plus service/domain limits; document upload has 10 MB request cap and service checks.
- **Transport:** HTTPS redirection and production HSTS; external provider security depends on configured HTTPS endpoint. Somee workflow permits plain FTP, explicitly a deployment risk.
- **Secrets:** user-secrets ID, environment/GitHub secrets and config keys; no secret values are reproduced here.
- **Payment:** HMAC-SHA256 fixed-time verification, ownership, positive/remaining checks and unique transaction reference.

## Confirmed weaknesses / review items

- `NotificationService.MarkAsReadAsync(notificationId)` has no user parameter; if controller does not independently confirm ownership, this is an IDOR risk.
- `AccountService.UpdateProfileAsync` schedule path bypasses future-appointment checks.
- No rate limiting/MFA/CAPTCHA; login has lockout but recovery/email diagnostic endpoints can still be abused within authorization boundaries.
- No explicit cookie `SecurePolicy`, `HttpOnly`, SameSite or expiration customization; framework defaults/environment behavior must be verified.
- Doctor activation changes business approval, not Identity lockout.
- Generic HTTP payment webhook parsing/provider contract requires production threat modeling and replay timestamps; reference uniqueness is its replay defense.
- Local document storage needs access controls, malware scanning and durable private storage in production.
- Audit middleware stores request details/IP; retention/privacy and tamper resistance are not implemented.

## Potential risks

Application-level overlap checking is not serializable; payment concurrent duplicates cause an error response even though the unique index prevents duplicates. Several direct DbContext admin actions increase risk of inconsistent validation. Status strings lack check constraints. `AllowedHosts="*"` is permissive. Production headers/CSP are not configured. Logging/provider exception messages must be monitored to prevent sensitive-data leakage.

## Privilege boundaries to defend orally

Authentication proves identity; role authorization proves broad capability; ownership checks prove access to the specific row. All three are needed. Anti-forgery protects a logged-in browser from cross-site POSTs but is not webhook authentication. HMAC authenticates webhook content, while the unique reference provides idempotency.


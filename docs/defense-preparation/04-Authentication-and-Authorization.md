# Authentication and Authorization

## Registration

`AccountController.Register` validates `RegisterViewModel`, calls `AccountService.RegisterAsync`, and sends a confirmation link when clinic settings require it. The service normalizes input, creates `ApplicationUser` through `UserManager.CreateAsync` (Identity hashes the password; plaintext is never stored), assigns `Patient`, creates a Patient with the same GUID-compatible identity, and saves. Failure to assign/create the profile deletes the new user where possible.

## Login/logout

`LoginAsync` uses `PasswordSignInAsync(email,password,rememberMe,lockoutOnFailure:true)`. Identity verifies the salted password hash and records failures. Successful login can still be rejected when dynamic `RequireEmailConfirmation` is on. Logout calls `SignInManager.SignOutAsync` to remove the auth cookie. Return URLs are accepted only through `Url.IsLocalUrl` in the controller.

## Tokens and recovery

Default Identity token providers create email-confirmation/reset tokens. Controller-generated links URL-encode tokens and send through `IAccountMessageSender`. Forgot-password deliberately returns a neutral confirmation response, avoiding account enumeration. Reset and confirmation delegate token validation to Identity. Admin reset generates a reset token and updates the security stamp, invalidating existing cookies after the one-minute validation interval.

## Profile workflow

`GetProfileAsync` combines Identity data with Patient or Doctor data. `UpdateProfileAsync` validates length/email/phone, role/profile consistency, patient fields and doctor specialization/fee/location/duration/schedules. Doctor fee/specialization changes create/update a pending `DoctorProfileChangeRequest`; location, duration, schedule and days off are updated immediately. `RefreshSignInAsync` refreshes claims/cookie after account changes.

## Authorization matrix

Controllers use role constants and ownership checks. Examples: appointment details allow admin, matching doctor, or matching patient; invoices perform similar ownership checks; doctors can view only assigned patients; medical records use `ClinicalStaff` (the comma-separated Doctor/Admin constant). `[ValidateAntiForgeryToken]` protects browser POSTs. The anonymous payment webhook uses `[IgnoreAntiforgeryToken]` but verifies a provider HMAC instead.

## Email adapters

DI selects SMTP when `Email:Provider=Smtp`, otherwise Brevo HTTP. Both implement `IAccountMessageSender`; failures propagate to controllers/workers and are handled/logged at their call sites. `EmailDiagnosticsController` is Admin-only and never returns configured credentials.

## Important files

`Program.cs`; `Domain/Users/ApplicationUser.cs`; `ClinicRoles.cs`; `Application/Accounts/*`; `Infrastructure/Services/AccountService.cs`; both message senders; `Persistence/IdentityInitializer.cs`; `Web/Controllers/AccountController.cs`; account ViewModels and views.

## Limitations

No MFA, external OAuth, rate limiter or custom cookie SameSite/Secure policy is configured in source (framework production defaults still apply). Password confirmation is dynamic and implemented after successful password sign-in rather than Identity's `RequireConfirmedEmail`. Account registration spans Identity and patient persistence without an explicit shared transaction. Tests cover profiles and Brevo behavior, not a complete login/lockout/token matrix.


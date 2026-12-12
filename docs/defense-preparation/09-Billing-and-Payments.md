# Billing, Transactions and Payments

There is no `Transaction` entity. Financial persistence is `Invoice` plus `Payment`; a provider transaction identifier is `Payment.TransactionReference`.

## Lifecycle

Appointment booking creates an `Unpaid` invoice equal to the doctor's consultation fee. `BillingService` lists or loads invoices with appointment/patient/doctor/payment details. `RecordPaymentAsync` validates positive amount, existing noncancelled invoice, unique/reference semantics and remaining balance; it creates a Completed payment, changes invoice to `PartiallyPaid` or `Paid`, adds a notification and saves.

Admin `Pay` records manual payments. An authenticated owner/Admin can call checkout. `InvoicesController.Checkout` calculates remaining amount and calls the configured `IOnlinePaymentGateway`. Mock checkout returns a local URL; real HTTP checkout sends provider data. The anonymous webhook reads its body/signature, verifies HMAC through the gateway, parses the provider notification and records the payment.

## Idempotency

Before insert, BillingService queries `Payments` by `TransactionReference`. Existing reference on the same invoice returns success (provider retry); reuse for another invoice returns failure. EF also defines a unique filtered index on non-null references. This protects sequential retries and makes the database reject concurrent duplicates. However, two concurrent requests can both see no row; one succeeds and the other receives an uncaught `DbUpdateException`. Thus duplicate persistence is prevented, but concurrent retry is not converted into a clean idempotent success.

## Gateways

- `MockOnlinePaymentGateway`: always configured; creates an internal mock URL and accepts its mock signature behavior. Development settings select it.
- `HttpOnlinePaymentGateway`: configured only with endpoint/API key/webhook secret; sends checkout using named `payments` HttpClient and verifies SHA-256 HMAC with constant-time comparison.

These adapters do not prove a particular production provider was successfully integrated. Currency and endpoint are configuration-driven.

## Security/validation

Manual payment is Admin-only. Invoice reads check patient ownership; webhook is anonymous by necessity and anti-forgery is ignored, but HMAC is mandatory. Amount cannot exceed remaining balance. Reference is unique in SQL. Missing protections include explicit currency reconciliation in `RecordPaymentAsync`, a payment-provider event table, a caught concurrency conflict, and a database check constraint for positive amounts/status values.


# Code-Level Concepts

| Concept | Actual example | Beginner explanation |
|---|---|---|
| Class/object | `Patient`, `AppointmentService` | A class is a blueprint; EF/DI create objects from it. |
| Interface/abstraction | `IOnlinePaymentGateway` | Defines what checkout must do without fixing the provider. |
| Inheritance | `Patient : Entity`, `ApplicationUser : IdentityUser` | Reuses base identity/ID behavior. |
| Polymorphism | Mock and HTTP gateways via `IOnlinePaymentGateway` | Same controller call produces provider-specific behavior. |
| Encapsulation | private setters and `Archive()` in `Patient.cs` | Changes happen through controlled methods. |
| Access modifiers | internal EF configuration classes; public contracts; private `Map` | Restrict what other code may call. |
| Primary constructor | `BillingService(ArabClinicDbContext dbContext)` | Constructor dependency is declared with the class. |
| Record | `AvailableSlotDto`, `BookAppointmentRequest` | Compact immutable data carrier with value equality. |
| Enum | framework `DayOfWeek` | Closed named values for weekdays. Business statuses are strings—no custom status enum. |
| Generics | `Task<T>`, `DbSet<T>`, `IReadOnlyList<T>` | Reusable type-safe containers/operations. |
| Collections | navigation `ICollection<Payment>`; lists/arrays | Hold multiple related objects. |
| Nullable refs | `string? Notes`, `<Nullable>enable</Nullable>` | Compiler tracks values that may be null. |
| LINQ/lambda | `.Where(a => a.DoctorId == doctorId)` | Declarative filtering; EF translates expressions to SQL. |
| async/await | `await dbContext.SaveChangesAsync(ct)` | Frees request threads while I/O waits. |
| CancellationToken | most service/controller signatures | Lets aborted requests cancel database/network work. |
| Exceptions | booking catches `DbUpdateException`; startup rethrows | Handles expected persistence race or fails fast. |
| DI | `AddScoped<IAppointmentService, AppointmentService>()` | Container constructs dependencies per request. |
| EF Core | DbContext/configurations/migrations | Maps objects and LINQ to SQL tables/queries. |
| DTO mapping | `BillingService.Map`, `PatientService.Map` | Returns purpose-built data, not tracked entities. |
| Model binding | `Create(AppointmentViewModel model)` | MVC builds a model from form fields. |
| Data annotations | `[Required]`, `[EmailAddress]`, `[Range]` | Declarative input validation. |
| ModelState | `if (!ModelState.IsValid) return View(model)` | Aggregates binding/validation errors. |
| IActionResult | controllers return View/Redirect/NotFound/Forbid | One action can produce different HTTP responses. |
| Authentication | `[Authorize]`, cookie middleware | Requires a signed-in identity. |
| Authorization | `[Authorize(Roles=...)]` plus ownership | Restricts role and resource access. |
| Anti-forgery | `[ValidateAntiForgeryToken]` on form POSTs | Binds browser form to a token/cookie to stop CSRF. |
| PRG | successful POST → `RedirectToAction` | Refresh does not resubmit mutation. |

## Code example

```csharp
// Infrastructure/Services/BillingService.cs
if (request.Amount <= 0)
    return (false, "Payment amount must be greater than zero.");

var invoice = await dbContext.Invoices
    .Include(i => i.Payments)
    .FirstOrDefaultAsync(i => i.InvoiceId == request.InvoiceId, cancellationToken);
```

This combines a record/request object, branch validation, async `Task`, LINQ lambda, EF eager loading, nullable result and cancellation. It is parameterized by EF, not string-built SQL.

Not present: custom business enums, domain events, CQRS/MediatR, generic repository, manual threads, SignalR, GraphQL, gRPC or a separate REST API for the main workflows.


using ArabClinic.Application.Invoices;
using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Invoices;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class BillingServiceTests
{
    private static int _nextInvoiceId = 1000;

    private static ArabClinicDbContext CreateDbContext() => new(
        new DbContextOptionsBuilder<ArabClinicDbContext>()
            .UseInMemoryDatabase($"BillingTests-{Guid.NewGuid()}")
            .Options);

    [Fact]
    public async Task ProviderRetryWithSameReferenceIsIdempotent()
    {
        await using var db = CreateDbContext();
        var invoice = await AddInvoiceAsync(db, 150m);
        var service = new BillingService(db);
        var request = new RecordPaymentRequest(invoice.InvoiceId, 150m, "Online", "provider-123");

        var first = await service.RecordPaymentAsync(request);
        var retry = await service.RecordPaymentAsync(request);

        Assert.True(first.Success, first.ErrorMessage);
        Assert.True(retry.Success, retry.ErrorMessage);
        Assert.Single(await db.Payments.ToListAsync());
        Assert.Equal("Paid", (await db.Invoices.SingleAsync()).Status);
    }

    [Fact]
    public async Task TransactionReferenceCannotBeReusedForAnotherInvoice()
    {
        await using var db = CreateDbContext();
        var first = await AddInvoiceAsync(db, 100m);
        var second = await AddInvoiceAsync(db, 100m);
        var service = new BillingService(db);

        var initial = await service.RecordPaymentAsync(
            new(first.InvoiceId, 100m, "Online", "provider-duplicate"));
        Assert.True(initial.Success, initial.ErrorMessage);
        var duplicate = await service.RecordPaymentAsync(
            new(second.InvoiceId, 100m, "Online", "provider-duplicate"));

        Assert.False(duplicate.Success);
        Assert.Contains("already been used", duplicate.ErrorMessage, StringComparison.Ordinal);
        Assert.Single(await db.Payments.ToListAsync());
    }

    [Fact]
    public async Task CancelledInvoiceRejectsPayment()
    {
        await using var db = CreateDbContext();
        var invoice = await AddInvoiceAsync(db, 100m, "Cancelled");

        var result = await new BillingService(db).RecordPaymentAsync(
            new(invoice.InvoiceId, 100m, "Online", "provider-cancelled"));

        Assert.False(result.Success);
        Assert.Empty(await db.Payments.ToListAsync());
    }

    private static async Task<Invoice> AddInvoiceAsync(
        ArabClinicDbContext db,
        decimal total,
        string status = "Unpaid")
    {
        var appointment = new Appointment
        {
            PatientId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid().ToString(),
            StartDateTime = DateTime.UtcNow.AddDays(1),
            EndDateTime = DateTime.UtcNow.AddDays(1).AddMinutes(30)
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        var invoice = new Invoice
        {
            InvoiceId = Interlocked.Increment(ref _nextInvoiceId),
            AppointmentId = appointment.AppointmentId,
            Appointment = appointment,
            TotalAmount = total,
            Status = status
        };
        appointment.Invoice = invoice;
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        return await db.Invoices.AsNoTracking().SingleAsync(item => item.AppointmentId == appointment.AppointmentId);
    }
}
using ArabClinic.Application.Accounts;
using ArabClinic.Application.Analytics;
using ArabClinic.Application.Appointments;
using ArabClinic.Application.ClinicSettings;
using ArabClinic.Application.Doctors;
using ArabClinic.Application.Invoices;
using ArabClinic.Application.MedicalRecords;
using ArabClinic.Application.Notifications;
using ArabClinic.Application.Patients;
using ArabClinic.Application.Specializations;
using ArabClinic.Application.Triage;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Persistence.Repositories;
using ArabClinic.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ArabClinic.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var useInMemory = string.Equals(configuration["Database:Provider"], "InMemory", StringComparison.OrdinalIgnoreCase);
        var connectionString = configuration.GetConnectionString("ArabClinic");
        if (!useInMemory && string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Connection string 'ArabClinic' is not configured.");
        services.AddDbContext<ArabClinicDbContext>(options =>
        {
            if (useInMemory) { options.UseInMemoryDatabase(configuration["Database:Name"] ?? "ArabClinicLocal"); return; }
            options.UseSqlServer(connectionString!, sql =>
            {
                sql.EnableRetryOnFailure(3);
            });
        });

        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IDoctorService, DoctorService>();
        services.AddSingleton<IDoctorImageStorage, LocalDoctorImageStorage>();
        services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();
        services.AddScoped<IAdminDoctorService, AdminDoctorService>();
        services.AddScoped<ISpecializationService, SpecializationService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddSingleton<IMedicalDocumentStorage, LocalMedicalDocumentStorage>();
        services.AddScoped<IMedicalVisitReadService, MedicalVisitReadService>();
        services.AddScoped<IMedicalVisitWriteService, MedicalVisitWriteService>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddHttpClient("payments");
        if (string.Equals(configuration["Payments:Provider"], "Mock", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IOnlinePaymentGateway, MockOnlinePaymentGateway>();
        else
            services.AddScoped<IOnlinePaymentGateway, HttpOnlinePaymentGateway>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddHttpClient("sms");
        services.AddScoped<INotificationChannelSender, NotificationChannelSender>();
        services.AddHostedService<NotificationDeliveryWorker>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddHttpClient("brevo", client =>
        {
            client.BaseAddress = new Uri("https://api.brevo.com/v3/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        if (string.Equals(configuration["Email:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IAccountMessageSender, SmtpAccountMessageSender>();
        else
            services.AddScoped<IAccountMessageSender, BrevoAccountMessageSender>();
        services.AddScoped<IClinicSettingsService, ClinicSettingsService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddHttpClient("gemini", client => client.Timeout = TimeSpan.FromSeconds(15));
        services.AddScoped<ISymptomAssessmentService, SymptomAssessmentService>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

        return services;
    }
}
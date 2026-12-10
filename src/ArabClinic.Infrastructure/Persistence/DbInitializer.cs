using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Doctors;
using ArabClinic.Domain.Invoices;
using ArabClinic.Domain.MedicalRecords;
using ArabClinic.Domain.Notifications;
using ArabClinic.Domain.Patients;
using ArabClinic.Domain.Specializations;
using ArabClinic.Domain.Users;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(ArabClinicDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (await context.Specializations.AnyAsync())
        {
            await EnsureSeededDoctorsAndSchedulesAsync(context);
            return;
        }

        // 1. Specializations
        var specializations = new List<Specialization>
        {
            new() { Name = "Cardiology", Description = "Advanced cardiac health, ECG, echocardiography, hypertension and preventative heart care." },
            new() { Name = "Neurology", Description = "Comprehensive brain, spine, migraine management, and neuromuscular disorder care." },
            new() { Name = "Orthopedics", Description = "Bone, joint, sports injury medicine, spine care, and musculoskeletal rehabilitation." },
            new() { Name = "Pediatrics", Description = "Compassionate infant, child, and adolescent healthcare, growth monitoring, and vaccines." },
            new() { Name = "Dermatology", Description = "Skin disease therapies, acne, eczema, laser treatments, and dermatological surgery." },
            new() { Name = "Ophthalmology", Description = "Vision exams, cataract care, retinal health, and advanced ophthalmic treatments." },
            new() { Name = "General Practice", Description = "Primary outpatient care, annual checkups, chronic wellness, and diagnostic triage." }
        };

        await context.Specializations.AddRangeAsync(specializations);
        await context.SaveChangesAsync();

        // 2. Doctor Users & Doctors (2 per department with complementary shifts and alternating Fridays)
        var doctorsList = await SeedDoctorsAsync(context, specializations);

        // 3. Patients
        var patientsData = new[]
        {
            (Id: Guid.Parse("11111111-1111-1111-1111-111111111111"), Name: "Ahmed Ali", Email: "ahmed.ali@example.com", Dob: new DateOnly(1985, 5, 12), Gender: "Male", Addr: "12 El Tahrir St, Downtown Cairo", Allergies: "Penicillin", Hist: "Mild hypertension (diagnosed 2021)"),
            (Id: Guid.Parse("22222222-2222-2222-2222-222222222222"), Name: "Fatima Hassan", Email: "fatima.hassan@example.com", Dob: new DateOnly(1992, 9, 24), Gender: "Female", Addr: "45 Nasr City, Cairo", Allergies: "None", Hist: "Mild seasonal asthma"),
            (Id: Guid.Parse("33333333-3333-3333-3333-333333333333"), Name: "Omar Mahmoud", Email: "omar.mahmoud@example.com", Dob: new DateOnly(1978, 11, 3), Gender: "Male", Addr: "88 Maadi Corniche, Cairo", Allergies: "Sulfa antibiotics", Hist: "Type 2 Diabetes, controlled on Metformin"),
            (Id: Guid.Parse("44444444-4444-4444-4444-444444444444"), Name: "Layla Nour", Email: "layla.nour@example.com", Dob: new DateOnly(2001, 4, 18), Gender: "Female", Addr: "15 Dokki, Giza", Allergies: "Peanuts", Hist: "No chronic conditions"),
            (Id: Guid.Parse("55555555-5555-5555-5555-555555555555"), Name: "Youssef Ibrahim", Email: "youssef.ibrahim@example.com", Dob: new DateOnly(1995, 7, 30), Gender: "Male", Addr: "22 Heliopolis, Cairo", Allergies: "None", Hist: "Right knee ACL reconstruction (2023)")
        };

        var patientsList = new List<Patient>();
        foreach (var p in patientsData)
        {
            var user = new ApplicationUser
            {
                Id = p.Id.ToString(),
                FullName = p.Name,
                Email = p.Email,
                UserName = p.Email,
                PhoneNumber = "+20 111 987 65" + p.Name.Length
            };

            await context.Users.AddAsync(user);

            var patient = new Patient(p.Name, p.Dob, p.Gender, p.Addr, p.Allergies, p.Hist)
            {
                UserId = user.Id
            };
            // Set Id
            typeof(Domain.Common.Entity).GetProperty("Id")?.SetValue(patient, p.Id);

            patientsList.Add(patient);
        }

        await context.Patients.AddRangeAsync(patientsList);
        await context.SaveChangesAsync();

        // 4. Appointments & Medical Records & Invoices
        var baseDate = DateTime.UtcNow.Date;

        // Appointment 1: Completed with Sarah Johnson (Cardiology)
        var app1 = new Appointment
        {
            PatientId = patientsList[0].Id,
            DoctorId = doctorsList[0].DoctorId,
            StartDateTime = baseDate.AddDays(-3).AddHours(10),
            EndDateTime = baseDate.AddDays(-3).AddHours(10).AddMinutes(45),
            Status = "Completed",
            Notes = "Routine cardiac evaluation and blood pressure check.",
            CreatedAt = baseDate.AddDays(-7)
        };

        app1.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = null,
            NewStatus = "Scheduled",
            ChangedByUserId = doctorsList[0].DoctorId,
            ChangedAt = baseDate.AddDays(-7)
        });
        app1.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = "Scheduled",
            NewStatus = "Completed",
            ChangedByUserId = doctorsList[0].DoctorId,
            ChangedAt = baseDate.AddDays(-3).AddHours(11)
        });

        var medRec1 = new MedicalRecord
        {
            Diagnosis = "Essential Hypertension - Controlled",
            Symptoms = "Occasional mild morning headache, resting BP 135/85 mmHg.",
            TreatmentNotes = "Continue low-sodium dietary habits. Maintain daily exercise routine. Keep current medication dosage.",
            CreatedAt = baseDate.AddDays(-3).AddHours(11)
        };

        var presc1 = new Prescription
        {
            IssuedAt = baseDate.AddDays(-3).AddHours(11)
        };
        presc1.Items.Add(new PrescriptionItem
        {
            MedicationName = "Amlodipine Besylate",
            Dosage = "5 mg",
            Frequency = "Once daily in the morning",
            Duration = "90 days"
        });
        presc1.Items.Add(new PrescriptionItem
        {
            MedicationName = "CoQ10 Heart Health Supplement",
            Dosage = "100 mg",
            Frequency = "Once daily with food",
            Duration = "30 days"
        });

        medRec1.Prescriptions.Add(presc1);
        medRec1.Documents.Add(new MedicalDocument
        {
            FileName = "ECG_Resting_Report.pdf",
            StorageKey = "docs/ecg_report_ahmed_ali.pdf",
            ContentType = "application/pdf",
            UploadedAt = baseDate.AddDays(-3).AddHours(11)
        });

        app1.MedicalRecord = medRec1;

        var invoice1 = new Invoice
        {
            TotalAmount = doctorsList[0].ConsultationFee,
            Status = "Paid",
            IssuedAt = baseDate.AddDays(-3).AddHours(11)
        };
        invoice1.Payments.Add(new Payment
        {
            Amount = doctorsList[0].ConsultationFee,
            PaymentMethod = "Credit Card",
            PaymentStatus = "Completed",
            PaidAt = baseDate.AddDays(-3).AddHours(11).AddMinutes(10),
            TransactionReference = "TXN-984321-VISA"
        });
        app1.Invoice = invoice1;

        // Appointment 2: Scheduled upcoming appointment
        var app2 = new Appointment
        {
            PatientId = patientsList[1].Id,
            DoctorId = doctorsList[1].DoctorId,
            StartDateTime = baseDate.AddDays(2).AddHours(14),
            EndDateTime = baseDate.AddDays(2).AddHours(14).AddMinutes(30),
            Status = "Scheduled",
            Notes = "Consultation for recurrent migraine symptoms.",
            CreatedAt = baseDate.AddDays(-1)
        };
        app2.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = null,
            NewStatus = "Scheduled",
            ChangedByUserId = doctorsList[1].DoctorId,
            ChangedAt = baseDate.AddDays(-1)
        });

        var invoice2 = new Invoice
        {
            TotalAmount = doctorsList[1].ConsultationFee,
            Status = "Unpaid",
            IssuedAt = baseDate.AddDays(-1)
        };
        app2.Invoice = invoice2;

        // Appointment 3: Scheduled with Dr. Emily Davis (Orthopedics)
        var app3 = new Appointment
        {
            PatientId = patientsList[4].Id,
            DoctorId = doctorsList[2].DoctorId,
            StartDateTime = baseDate.AddDays(3).AddHours(11),
            EndDateTime = baseDate.AddDays(3).AddHours(11).AddMinutes(45),
            Status = "Scheduled",
            Notes = "Follow-up check on right knee post-operative stability.",
            CreatedAt = baseDate
        };
        app3.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = null,
            NewStatus = "Scheduled",
            ChangedByUserId = doctorsList[2].DoctorId,
            ChangedAt = baseDate
        });

        var invoice3 = new Invoice
        {
            TotalAmount = doctorsList[2].ConsultationFee,
            Status = "Unpaid",
            IssuedAt = baseDate
        };
        app3.Invoice = invoice3;

        // Appointment 4: Cancelled appointment
        var app4 = new Appointment
        {
            PatientId = patientsList[2].Id,
            DoctorId = doctorsList[6].DoctorId,
            StartDateTime = baseDate.AddDays(-1).AddHours(15),
            EndDateTime = baseDate.AddDays(-1).AddHours(15).AddMinutes(30),
            Status = "Cancelled",
            Notes = "Patient requested cancellation due to travel schedule.",
            CreatedAt = baseDate.AddDays(-5)
        };
        app4.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = null,
            NewStatus = "Scheduled",
            ChangedByUserId = doctorsList[6].DoctorId,
            ChangedAt = baseDate.AddDays(-5)
        });
        app4.StatusHistories.Add(new AppointmentStatusHistory
        {
            OldStatus = "Scheduled",
            NewStatus = "Cancelled",
            ChangedByUserId = patientsList[2].Id.ToString(),
            ChangedAt = baseDate.AddDays(-2)
        });

        await context.Appointments.AddRangeAsync(app1, app2, app3, app4);
        await context.SaveChangesAsync();

        // 5. Notifications & Preferences
        var notif1 = new Notification
        {
            UserId = patientsList[0].Id.ToString(),
            Message = "Your consultation with Dr. Sarah Johnson has been completed. Your medical record and prescription are ready.",
            IsRead = true,
            CreatedAt = baseDate.AddDays(-3).AddHours(11)
        };
        notif1.DeliveryLogs.Add(new NotificationDeliveryLog
        {
            Channel = "Email",
            DeliveryStatus = "Sent",
            ProviderMessageId = "MSG-EMAIL-823910",
            SentAt = baseDate.AddDays(-3).AddHours(11).AddMinutes(1)
        });

        var notif2 = new Notification
        {
            UserId = patientsList[1].Id.ToString(),
            Message = "Reminder: You have an upcoming appointment with Dr. Michael Chen in Neurology on " + baseDate.AddDays(2).ToShortDateString() + " at 2:00 PM.",
            IsRead = false,
            CreatedAt = baseDate.AddDays(-1)
        };
        notif2.DeliveryLogs.Add(new NotificationDeliveryLog
        {
            Channel = "SMS",
            DeliveryStatus = "Sent",
            ProviderMessageId = "MSG-SMS-449120",
            SentAt = baseDate.AddDays(-1).AddMinutes(5)
        });

        await context.Notifications.AddRangeAsync(notif1, notif2);

        foreach (var p in patientsList)
        {
            await context.NotificationPreferences.AddAsync(new NotificationPreference
            {
                UserId = p.Id.ToString(),
                EmailEnabled = true,
                SmsEnabled = true
            });
        }

        await context.SaveChangesAsync();
    }

    private sealed record SeededDoctorDefinition(
        string Id,
        string Name,
        string Email,
        string PhoneNumber,
        string Specialization,
        decimal Fee,
        string Location,
        string ShiftTrack);

    private static readonly SeededDoctorDefinition[] SeededDoctors =
    [
        // Original 7 (one per department)
        new("doc-sarah-johnson", "Dr. Sarah Johnson", "sarah.johnson@arabclinic.com", "+20 100 123 4511", "Cardiology", 450.00m, "Building A, Clinic 201", "1A"),
        new("doc-michael-chen", "Dr. Michael Chen", "michael.chen@arabclinic.com", "+20 100 123 4512", "Neurology", 500.00m, "Building B, Clinic 105", "2A"),
        new("doc-emily-davis", "Dr. Emily Davis", "emily.davis@arabclinic.com", "+20 100 123 4513", "Orthopedics", 400.00m, "Building A, Clinic 302", "1A"),
        new("doc-robert-smith", "Dr. Robert Smith", "robert.smith@arabclinic.com", "+20 100 123 4514", "Pediatrics", 350.00m, "Building C, Clinic 101", "2A"),
        new("doc-lisa-brown", "Dr. Lisa Brown", "lisa.brown@arabclinic.com", "+20 100 123 4515", "Dermatology", 380.00m, "Building B, Clinic 204", "1A"),
        new("doc-david-wilson", "Dr. David Wilson", "david.wilson@arabclinic.com", "+20 100 123 4516", "Ophthalmology", 420.00m, "Building A, Clinic 108", "2A"),
        new("doc-maria-rodriguez", "Dr. Maria Rodriguez", "maria.rodriguez@arabclinic.com", "+20 100 123 4517", "General Practice", 300.00m, "Building C, Clinic 102", "1A"),

        // Second doctor per department (complementary days, morning/evening shifts, alternating Fridays)
        new("doc-tariq-mansour", "Dr. Tariq Mansour", "tariq.mansour@arabclinic.com", "+20 100 234 5601", "Cardiology", 420.00m, "Building A, Clinic 203", "1B"),
        new("doc-nadia-elsayed", "Dr. Nadia El-Sayed", "nadia.elsayed@arabclinic.com", "+20 100 234 5602", "Neurology", 480.00m, "Building B, Clinic 107", "2B"),
        new("doc-karim-adel", "Dr. Karim Adel", "karim.adel@arabclinic.com", "+20 100 234 5603", "Orthopedics", 390.00m, "Building A, Clinic 305", "1B"),
        new("doc-hana-farouk", "Dr. Hana Farouk", "hana.farouk@arabclinic.com", "+20 100 234 5604", "Pediatrics", 340.00m, "Building C, Clinic 103", "2B"),
        new("doc-sherif-nabil", "Dr. Sherif Nabil", "sherif.nabil@arabclinic.com", "+20 100 234 5605", "Dermatology", 360.00m, "Building B, Clinic 206", "1B"),
        new("doc-salma-mostafa", "Dr. Salma Mostafa", "salma.mostafa@arabclinic.com", "+20 100 234 5606", "Ophthalmology", 410.00m, "Building A, Clinic 110", "2B"),
        new("doc-amr-soliman", "Dr. Amr Soliman", "amr.soliman@arabclinic.com", "+20 100 234 5607", "General Practice", 290.00m, "Building C, Clinic 104", "1B")
    ];

    private static async Task<List<Doctor>> SeedDoctorsAsync(ArabClinicDbContext context, IReadOnlyList<Specialization> specializations)
    {
        var doctorsList = new List<Doctor>();
        foreach (var item in SeededDoctors)
        {
            var user = CreateDoctorUser(item);
            await context.Users.AddAsync(user);

            var spec = specializations.First(s => s.Name == item.Specialization);
            var doctor = CreateDoctorEntity(item, spec.SpecializationId);
            doctorsList.Add(doctor);
        }

        await context.Doctors.AddRangeAsync(doctorsList);
        await context.SaveChangesAsync();
        return doctorsList;
    }

    private static async Task EnsureSeededDoctorsAndSchedulesAsync(ArabClinicDbContext context)
    {
        var specializations = await context.Specializations.AsNoTracking()
            .ToDictionaryAsync(s => s.Name, s => s.SpecializationId, StringComparer.OrdinalIgnoreCase);

        var seededIds = SeededDoctors.Select(d => d.Id).ToArray();
        var existingUserIds = (await context.Users.AsNoTracking()
            .Where(u => seededIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingDoctors = await context.Doctors
            .Include(d => d.Schedules)
            .Where(d => seededIds.Contains(d.DoctorId))
            .ToDictionaryAsync(d => d.DoctorId, StringComparer.OrdinalIgnoreCase);

        var changed = false;
        foreach (var item in SeededDoctors)
        {
            if (!specializations.TryGetValue(item.Specialization, out var specializationId))
            {
                continue;
            }

            if (!existingUserIds.Contains(item.Id))
            {
                await context.Users.AddAsync(CreateDoctorUser(item));
                changed = true;
            }

            if (!existingDoctors.TryGetValue(item.Id, out var doctor))
            {
                await context.Doctors.AddAsync(CreateDoctorEntity(item, specializationId));
                changed = true;
            }
            else if (IsLegacyFullDaySchedule(doctor.Schedules))
            {
                context.DoctorSchedules.RemoveRange(doctor.Schedules);
                foreach (var schedule in BuildDoctorSchedules(item.Id, item.ShiftTrack))
                {
                    doctor.Schedules.Add(schedule);
                }
                changed = true;
            }
        }

        if (changed)
        {
            await context.SaveChangesAsync();
        }
    }

    private static ApplicationUser CreateDoctorUser(SeededDoctorDefinition item) =>
        new()
        {
            Id = item.Id,
            FullName = item.Name,
            Email = item.Email,
            NormalizedEmail = item.Email.ToUpperInvariant(),
            UserName = item.Email,
            NormalizedUserName = item.Email.ToUpperInvariant(),
            PhoneNumber = item.PhoneNumber
        };

    private static Doctor CreateDoctorEntity(SeededDoctorDefinition item, int specializationId)
    {
        var doctor = new Doctor
        {
            DoctorId = item.Id,
            SpecializationId = specializationId,
            ConsultationFee = item.Fee,
            Location = item.Location,
            IsApproved = true
        };

        foreach (var schedule in BuildDoctorSchedules(item.Id, item.ShiftTrack))
        {
            doctor.Schedules.Add(schedule);
        }

        doctor.DaysOff.Add(new DoctorDayOff
        {
            DoctorId = item.Id,
            StartDateTime = DateTime.UtcNow.Date.AddDays(20).AddHours(8),
            EndDateTime = DateTime.UtcNow.Date.AddDays(22).AddHours(18),
            Reason = "Annual Medical Congress attendance"
        });

        return doctor;
    }

    private static IReadOnlyList<DoctorSchedule> BuildDoctorSchedules(string doctorId, string shiftTrack)
    {
        var morningStart = new TimeSpan(9, 0, 0);
        var morningEnd = new TimeSpan(13, 0, 0);
        var eveningStart = new TimeSpan(13, 0, 0);
        var eveningEnd = new TimeSpan(17, 0, 0);

        return shiftTrack switch
        {
            "1A" =>
            [
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Sunday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Tuesday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Wednesday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Friday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EvenWeeks }
            ],
            "1B" =>
            [
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Monday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Wednesday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Thursday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Friday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.OddWeeks }
            ],
            "2A" =>
            [
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Monday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Tuesday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Thursday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Friday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.OddWeeks }
            ],
            "2B" =>
            [
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Sunday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Tuesday, StartTime = eveningStart, EndTime = eveningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Wednesday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EveryWeek },
                new DoctorSchedule { DoctorId = doctorId, DayOfWeek = DayOfWeek.Friday, StartTime = morningStart, EndTime = morningEnd, WeekPattern = ScheduleWeekPattern.EvenWeeks }
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(shiftTrack), shiftTrack, "Unsupported shift track.")
        };
    }

    private static bool IsLegacyFullDaySchedule(ICollection<DoctorSchedule> schedules) =>
        schedules.Count == 5
        && schedules.All(s =>
            s.WeekPattern == ScheduleWeekPattern.EveryWeek
            && s.DayOfWeek is >= DayOfWeek.Monday and <= DayOfWeek.Friday
            && s.StartTime == TimeSpan.FromHours(9)
            && s.EndTime == TimeSpan.FromHours(17));
}
using ArabClinic.Domain.Appointments;
using ArabClinic.Domain.Patients;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;

namespace ArabClinic.UnitTests.Infrastructure.Patients;

public sealed class PatientRepositoryTests
{
    [Fact]
    public async Task RepositoryPersistsReadsUpdatesAndDeletesPatient()
    {
        var options = new DbContextOptionsBuilder<ArabClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ArabClinicDbContext(options);
        var repository = new PatientRepository(dbContext);
        var patient = new Patient("Ahmed Ali", new DateOnly(1990, 1, 1));

        await repository.AddAsync(patient);
        await repository.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var persisted = await repository.GetByIdAsync(patient.Id);
        Assert.NotNull(persisted);
        Assert.Equal("Ahmed Ali", persisted.FullName);

        persisted.UpdateDetails("Ahmed Hassan", new DateOnly(1991, 2, 2));
        await repository.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var updated = await repository.GetByIdAsync(patient.Id);
        Assert.NotNull(updated);
        Assert.Equal("Ahmed Hassan", updated.FullName);
        Assert.Equal(new DateOnly(1991, 2, 2), updated.DateOfBirth);

        repository.Remove(updated);
        await repository.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        Assert.Null(await repository.GetByIdAsync(patient.Id));
    }

    [Fact]
    public async Task RepositoryListsArchivedPatientsAndRestoresTheSelectedRecord()
    {
        var options = new DbContextOptionsBuilder<ArabClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ArabClinicDbContext(options);
        var repository = new PatientRepository(dbContext);
        var activePatient = new Patient("Active Patient", new DateOnly(1990, 1, 1));
        var archivedPatient = new Patient("Archived Patient", new DateOnly(1992, 2, 2));
        archivedPatient.Archive();
        await repository.AddAsync(activePatient);
        await repository.AddAsync(archivedPatient);
        await repository.SaveChangesAsync();

        var archived = await repository.GetArchivedAsync();

        Assert.Single(archived);
        Assert.Equal(archivedPatient.Id, archived[0].Id);
        var selected = await repository.GetArchivedByIdAsync(archivedPatient.Id);
        Assert.NotNull(selected);
        selected.Restore();
        await repository.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        Assert.Empty(await repository.GetArchivedAsync());
        Assert.Equal(2, (await repository.GetAllAsync()).Count);
        var restored = await repository.GetByIdAsync(archivedPatient.Id);
        Assert.NotNull(restored);
        Assert.Null(restored.ArchivedAt);
    }

    [Fact]
    public async Task RepositoryReturnsOnlyActivePatientsAssignedToDoctor()
    {
        var options = new DbContextOptionsBuilder<ArabClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var dbContext = new ArabClinicDbContext(options);
        var assigned = new Patient("Assigned", new DateOnly(1990, 1, 1));
        var other = new Patient("Other", new DateOnly(1991, 1, 1));
        dbContext.Patients.AddRange(assigned, other);
        dbContext.Appointments.AddRange(
            new Appointment { PatientId = assigned.Id, Patient = assigned, DoctorId = "doctor-1", StartDateTime = DateTime.UtcNow, EndDateTime = DateTime.UtcNow.AddMinutes(30) },
            new Appointment { PatientId = other.Id, Patient = other, DoctorId = "doctor-2", StartDateTime = DateTime.UtcNow, EndDateTime = DateTime.UtcNow.AddMinutes(30) });
        await dbContext.SaveChangesAsync();

        var result = await new PatientRepository(dbContext).GetAssignedToDoctorAsync("doctor-1");

        Assert.Single(result);
        Assert.Equal(assigned.Id, result[0].Id);
    }
}
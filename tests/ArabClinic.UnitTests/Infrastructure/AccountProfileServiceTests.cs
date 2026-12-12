using ArabClinic.Application.Accounts;
using ArabClinic.Domain.Doctors;
using ArabClinic.Domain.Patients;
using ArabClinic.Domain.Specializations;
using ArabClinic.Domain.Users;
using ArabClinic.Infrastructure.Persistence;
using ArabClinic.Infrastructure.Services;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArabClinic.UnitTests.Infrastructure;

public sealed class AccountProfileServiceTests
{
    [Fact]
    public async Task ChangePasswordRequiresTheCurrentPasswordAndRefreshesSignIn()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("password@test.local");

        var result = await test.Service.ChangePasswordAsync(user.Id, "Strong-Pass123!", "New-Strong456!");

        Assert.True(result.Succeeded);
        Assert.Equal(user.Id, test.SignInManager.RefreshedUserId);
        Assert.True((await test.UserManager.CheckPasswordAsync(user, "New-Strong456!")));
        Assert.False(await test.UserManager.CheckPasswordAsync(user, "Strong-Pass123!"));
    }

    [Fact]
    public async Task ChangePasswordRejectsAnIncorrectCurrentPassword()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("password@test.local");

        var result = await test.Service.ChangePasswordAsync(user.Id, "Wrong-Password123!", "New-Strong456!");

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
        Assert.Null(test.SignInManager.RefreshedUserId);
        Assert.True(await test.UserManager.CheckPasswordAsync(user, "Strong-Pass123!"));
    }

    [Fact]
    public async Task ChangePasswordRejectsNewPasswordThatFailsIdentityPolicy()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("password@test.local");

        var result = await test.Service.ChangePasswordAsync(user.Id, "Strong-Pass123!", "weak");

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
        Assert.True(await test.UserManager.CheckPasswordAsync(user, "Strong-Pass123!"));
    }

    [Fact]
    public async Task PasswordResetTokenChangesThePassword()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("recover@test.local");
        var token = await test.Service.CreatePasswordResetTokenAsync(user.Email!);

        Assert.NotNull(token);
        var result = await test.Service.ResetPasswordAsync(user.Email!, token, "Recovered-Password456!");

        Assert.True(result.Succeeded);
        Assert.True(await test.UserManager.CheckPasswordAsync(user, "Recovered-Password456!"));
    }

    [Fact]
    public async Task AdminPasswordResetChangesPasswordAndInvalidatesExistingSessions()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("admin-reset@test.local");
        var originalSecurityStamp = user.SecurityStamp;

        var result = await test.Service.AdminResetPasswordAsync(user.Id, "Temporary-Password456!");

        Assert.True(result.Succeeded);
        var updated = await test.UserManager.FindByIdAsync(user.Id);
        Assert.NotNull(updated);
        Assert.True(await test.UserManager.CheckPasswordAsync(updated, "Temporary-Password456!"));
        Assert.NotEqual(originalSecurityStamp, updated.SecurityStamp);
    }

    [Fact]
    public async Task EmailConfirmationTokenConfirmsTheAddress()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("confirm@test.local");
        user.EmailConfirmed = false;
        Assert.True((await test.UserManager.UpdateAsync(user)).Succeeded);
        var confirmation = await test.Service.CreateEmailConfirmationTokenAsync(user.Email!);

        Assert.NotNull(confirmation);
        var result = await test.Service.ConfirmEmailAsync(confirmation.Value.UserId, confirmation.Value.Token);

        Assert.True(result.Succeeded);
        Assert.True((await test.UserManager.FindByIdAsync(user.Id))!.EmailConfirmed);
    }

    [Fact]
    public async Task GetProfileReturnsTheAuthenticatedUsersPatientFields()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("patient@test.local");
        test.Db.Patients.Add(new Patient("Patient Name", new DateOnly(1990, 3, 4), "Female")
        {
            UserId = user.Id,
            Address = "Cairo",
            Allergies = "Peanuts",
            MedicalHistory = "Asthma"
        });
        await test.Db.SaveChangesAsync();

        var profile = await test.Service.GetProfileAsync(user.Id);

        Assert.NotNull(profile);
        Assert.Contains(ClinicRoles.Patient, profile.Roles);
        Assert.NotNull(profile.Patient);
        Assert.Null(profile.Doctor);
        Assert.Equal("Patient Name", profile.FullName);
        Assert.Equal("Peanuts", profile.Patient.Allergies);
    }

    [Fact]
    public async Task UpdateProfileSynchronizesEmailUsernameAndPatientNameForOwner()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("old@test.local");
        var patient = new Patient("Old Name", new DateOnly(1990, 3, 4), "Female") { UserId = user.Id };
        test.Db.Patients.Add(patient);
        await test.Db.SaveChangesAsync();

        var result = await test.Service.UpdateProfileAsync(user.Id, new UpdateAccountProfileRequest(
            "New Name", "new@test.local", "+201000000000",
            new PatientProfileUpdate(new DateOnly(1991, 5, 6), "Female", "Alexandria", "None", "Updated history"),
            null));

        Assert.True(result.Succeeded);
        var updatedUser = await test.UserManager.FindByIdAsync(user.Id);
        Assert.NotNull(updatedUser);
        Assert.Equal("new@test.local", updatedUser.Email);
        Assert.Equal("new@test.local", updatedUser.UserName);
        Assert.True(updatedUser.EmailConfirmed);
        Assert.Equal("New Name", updatedUser.FullName);

        var updatedPatient = await test.Db.Patients.AsNoTracking().SingleAsync(item => item.UserId == user.Id);
        Assert.Equal("New Name", updatedPatient.FullName);
        Assert.Equal(new DateOnly(1991, 5, 6), updatedPatient.DateOfBirth);
        Assert.Equal("Alexandria", updatedPatient.Address);
        Assert.Equal("Updated history", updatedPatient.MedicalHistory);
        Assert.Equal(user.Id, test.SignInManager.RefreshedUserId);
    }

    [Fact]
    public async Task UpdateProfileRejectsRolePayloadNotOwnedByUser()
    {
        await using var test = await TestContext.CreateAsync();
        var admin = await test.CreateUserAsync("admin@test.local", ClinicRoles.Admin);
        var specialization = new Specialization { Name = "Test Specialty" };
        test.Db.Specializations.Add(specialization);
        await test.Db.SaveChangesAsync();

        var result = await test.Service.UpdateProfileAsync(admin.Id, new UpdateAccountProfileRequest(
            "Admin", admin.Email!, null, null,
            new DoctorProfileUpdate(specialization.SpecializationId, 10, "Room 1", 30, [], [])));

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, error => error.Contains("cannot update a doctor profile", StringComparison.OrdinalIgnoreCase));
        Assert.Null(await test.Db.Doctors.SingleOrDefaultAsync());
    }

    [Fact]
    public async Task UpdateProfileRejectsDuplicateEmailWithoutSavingProfileChanges()
    {
        await using var test = await TestContext.CreateAsync();
        var user = await test.CreatePatientAsync("patient@test.local");
        var originalFullName = user.FullName;
        var other = await test.CreateUserAsync("other@test.local", ClinicRoles.Admin);
        test.Db.Patients.Add(new Patient("Old Name", new DateOnly(1990, 3, 4), "Female") { UserId = user.Id });
        await test.Db.SaveChangesAsync();

        var result = await test.Service.UpdateProfileAsync(user.Id, new UpdateAccountProfileRequest(
            "Changed Name", other.Email!, null,
            new PatientProfileUpdate(new DateOnly(1991, 5, 6), "Female", "Changed", null, null), null));

        Assert.False(result.Succeeded);
        var persistedUser = await test.Db.Users.AsNoTracking().SingleAsync(item => item.Id == user.Id);
        var persistedPatient = await test.Db.Patients.AsNoTracking().SingleAsync(item => item.UserId == user.Id);
        Assert.Equal("patient@test.local", persistedUser.Email);
        Assert.Equal(originalFullName, persistedUser.FullName);
        Assert.Equal("Old Name", persistedPatient.FullName);
        Assert.Null(persistedPatient.MedicalHistory);
    }

    [Fact]
    public async Task UpdateDoctorProfileReplacesOnlyThatDoctorsScheduleAndPracticeFields()
    {
        await using var test = await TestContext.CreateAsync();
        var doctorUser = await test.CreateUserAsync("doctor@test.local", ClinicRoles.Doctor);
        var specialization = new Specialization { Name = "Cardiology" };
        var doctor = new Doctor
        {
            DoctorId = doctorUser.Id,
            User = doctorUser,
            Specialization = specialization,
            ConsultationFee = 20,
            Location = "Old room",
            Schedules = { new DoctorSchedule { DayOfWeek = DayOfWeek.Monday, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(12) } }
        };
        test.Db.Doctors.Add(doctor);
        await test.Db.SaveChangesAsync();

        var profile = await test.Service.GetProfileAsync(doctorUser.Id);
        Assert.NotNull(profile);
        Assert.Null(profile.Patient);
        Assert.NotNull(profile.Doctor);
        Assert.Equal("Cardiology", profile.Doctor.SpecializationName);

        var result = await test.Service.UpdateProfileAsync(doctorUser.Id, new UpdateAccountProfileRequest(
            doctorUser.FullName, doctorUser.Email!, doctorUser.PhoneNumber, null,
            new DoctorProfileUpdate(specialization.SpecializationId, 50, "New room", 45,
                [new DoctorScheduleUpdate(DayOfWeek.Tuesday, TimeSpan.FromHours(10), TimeSpan.FromHours(16))], [])));

        Assert.True(result.Succeeded);
        var updated = await test.Db.Doctors.AsNoTracking().Include(item => item.Schedules).SingleAsync();
        Assert.Equal(20, updated.ConsultationFee);
        var pending = await test.Db.DoctorProfileChangeRequests.AsNoTracking().SingleAsync();
        Assert.Equal(50, pending.RequestedConsultationFee);
        Assert.Equal("Pending", pending.Status);
        Assert.Equal("New room", updated.Location);
        Assert.Equal(45, updated.SlotDurationMinutes);
        Assert.Collection(updated.Schedules,
            schedule =>
            {
                Assert.Equal(DayOfWeek.Tuesday, schedule.DayOfWeek);
                Assert.Equal(TimeSpan.FromHours(10), schedule.StartTime);
            });
    }

    private sealed class TestContext : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;
        private readonly AsyncServiceScope _scope;

        private TestContext(ServiceProvider provider, AsyncServiceScope scope)
        {
            _provider = provider;
            _scope = scope;
            Db = scope.ServiceProvider.GetRequiredService<ArabClinicDbContext>();
            UserManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            SignInManager = (TestSignInManager)scope.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();
            Service = new AccountService(UserManager, SignInManager, Db);
        }

        public ArabClinicDbContext Db { get; }
        public UserManager<ApplicationUser> UserManager { get; }
        public TestSignInManager SignInManager { get; }
        public AccountService Service { get; }

        public static async Task<TestContext> CreateAsync()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddHttpContextAccessor();
            services.AddDbContext<ArabClinicDbContext>(options => options.UseInMemoryDatabase($"AccountProfile-{Guid.NewGuid()}"));
            services.AddIdentity<ApplicationUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
                .AddEntityFrameworkStores<ArabClinicDbContext>()
                .AddDefaultTokenProviders();
            services.Replace(ServiceDescriptor.Scoped<SignInManager<ApplicationUser>, TestSignInManager>());
            var provider = services.BuildServiceProvider();
            var scope = provider.CreateAsyncScope();
            var context = new TestContext(provider, scope);
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in new[] { ClinicRoles.Patient, ClinicRoles.Doctor, ClinicRoles.Admin })
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
            return context;
        }

        public Task<ApplicationUser> CreatePatientAsync(string email) => CreateUserAsync(email, ClinicRoles.Patient);

        public async Task<ApplicationUser> CreateUserAsync(string email, string role)
        {
            var user = new ApplicationUser
            {
                FullName = "Test User",
                Email = email,
                UserName = email,
                EmailConfirmed = true
            };
            var created = await UserManager.CreateAsync(user, "Strong-Pass123!");
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(item => item.Description)));
            var assigned = await UserManager.AddToRoleAsync(user, role);
            Assert.True(assigned.Succeeded, string.Join("; ", assigned.Errors.Select(item => item.Description)));
            return user;
        }

        public async ValueTask DisposeAsync()
        {
            await _scope.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    private sealed class TestSignInManager(
        UserManager<ApplicationUser> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<ApplicationUser> claimsFactory,
        IOptions<IdentityOptions> options,
        ILogger<SignInManager<ApplicationUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<ApplicationUser> confirmation)
        : SignInManager<ApplicationUser>(userManager, contextAccessor, claimsFactory, options, logger, schemes, confirmation)
    {
        public string? RefreshedUserId { get; private set; }

        public override Task RefreshSignInAsync(ApplicationUser user)
        {
            RefreshedUserId = user.Id;
            return Task.CompletedTask;
        }
    }
}

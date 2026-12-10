using ArabClinic.Application.Doctors;

namespace ArabClinic.Web.Models.Doctors;

public static class DoctorImageHelper
{
    private static readonly Dictionary<string, string> DoctorPortraitsById =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["doc-sarah-johnson"] = "~/assets/img/health/doctor-sarah-johnson.jpg",
            ["doc-tariq-mansour"] = "~/assets/img/health/staff-7.webp",
            ["doc-michael-chen"] = "~/assets/img/health/staff-5.webp",
            ["doc-nadia-elsayed"] = "~/assets/img/health/staff-10.webp",
            ["doc-emily-davis"] = "~/assets/img/health/doctor-emily-davis.jpg",
            ["doc-karim-adel"] = "~/assets/img/health/staff-8.webp",
            ["doc-robert-smith"] = "~/assets/img/health/staff-2.webp",
            ["doc-hana-farouk"] = "~/assets/img/health/staff-6.webp",
            ["doc-lisa-brown"] = "~/assets/img/health/staff-3.webp",
            ["doc-sherif-nabil"] = "~/assets/img/health/doctor-sherif-nabil.jpg",
            ["doc-david-wilson"] = "~/assets/img/health/staff-1.webp",
            ["doc-salma-mostafa"] = "~/assets/img/health/staff-14.webp",
            ["doc-maria-rodriguez"] = "~/assets/img/health/staff-4.webp",
            ["doc-amr-soliman"] = "~/assets/img/health/doctor-amr-soliman.jpg"
        };

    private static readonly Dictionary<string, string> DoctorPortraitsByName =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Dr. Emily Davis"] = "~/assets/img/health/doctor-emily-davis.jpg",
            ["Emily Davis"] = "~/assets/img/health/doctor-emily-davis.jpg",
            ["Dr. Sarah Johnson"] = "~/assets/img/health/doctor-sarah-johnson.jpg",
            ["Sarah Johnson"] = "~/assets/img/health/doctor-sarah-johnson.jpg",
            ["Dr. Tariq Mansour"] = "~/assets/img/health/staff-7.webp",
            ["Dr. Nadia El-Sayed"] = "~/assets/img/health/staff-10.webp",
            ["Dr. Karim Adel"] = "~/assets/img/health/staff-8.webp",
            ["Dr. Hana Farouk"] = "~/assets/img/health/staff-6.webp",
            ["Dr. Sherif Nabil"] = "~/assets/img/health/doctor-sherif-nabil.jpg",
            ["Dr. Salma Mostafa"] = "~/assets/img/health/staff-14.webp",
            ["Dr. Amr Soliman"] = "~/assets/img/health/doctor-amr-soliman.jpg"
        };

    /// <summary>
    /// Resolves the virtual portrait path for a doctor card or profile page.
    /// </summary>
    public static string GetPortraitPath(DoctorDto doctor, int index = 0)
    {
        ArgumentNullException.ThrowIfNull(doctor);

        if (DoctorPortraitsById.TryGetValue(doctor.DoctorId, out var pathById))
        {
            return pathById;
        }

        if (DoctorPortraitsByName.TryGetValue(doctor.FullName.Trim(), out var pathByName))
        {
            return pathByName;
        }

        var staffIndex = Math.Abs(index % 6) + 1;
        return $"~/assets/img/health/staff-{staffIndex}.webp";
    }
}

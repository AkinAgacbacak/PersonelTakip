using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using Windows.Devices.Geolocation;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Bu bilgisayarın kimliği ve konumu.</summary>
static class Donanim
{
    /// <summary>Windows kurulum kimliğinin hash'i. Ham kimlik saklanmaz.</summary>
    public static string CihazKimligi { get; } = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("PTK" +
        (Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", null) ?? Environment.MachineName))));

    /// <summary>Windows konum servisinden okur. İzin yoksa veya bulunamazsa null döner.</summary>
    public static async Task<Konum?> KonumAl()
    {
        try
        {
            if (await Geolocator.RequestAccessAsync() != GeolocationAccessStatus.Allowed) return null;
            var yer = await new Geolocator { DesiredAccuracy = PositionAccuracy.High }
                .GetGeopositionAsync(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(8));
            return new Konum(yer.Coordinate.Point.Position.Latitude, yer.Coordinate.Point.Position.Longitude);
        }
        catch (Exception)
        {
            return null; // Konum servisi farklı COM hataları verir; hepsi "konum yok" demektir.
        }
    }
}

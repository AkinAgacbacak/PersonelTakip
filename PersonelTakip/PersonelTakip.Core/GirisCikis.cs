namespace PersonelTakip.Core;

public enum IslemYontemi { Elle, KonumSecimi, SubeQr, KisiselQr, KartQr, Api }

/// <summary>Bir personelin işe giriş ve çıkış kaydı. Çıkış boşsa personel içeridedir.</summary>
public class GirisCikis : Varlik
{
    public GirisCikis(Personel personel, DateTime giris, DateTime? cikis = null, int molaDakika = 0,
        DateTime? molaBaslangic = null, OnayDurumu durum = OnayDurumu.Onaylandi)
    {
        Personel = personel;
        Giris = giris;
        MolaDakika = molaDakika;
        MolaBaslangic = molaBaslangic;
        Durum = durum;
        if (cikis is { } c) CikisYap(c);
    }

    public Personel Personel { get; }
    public DateTime Giris { get; }
    public DateTime? Cikis { get; private set; }

    public Sube? Sube { get; init; }
    public IslemYontemi Yontem { get; init; }
    public string CihazKimligi { get; init; } = "";

    /// <summary>Konum dışı yapılan işlemin nedeni. Doluysa kayıt yönetici onayı bekler.</summary>
    public string KonumDisiNedeni { get; init; } = "";

    public string Mazeret { get; set; } = "";

    /// <summary>Şüpheli bulunan noktalar. Boşsa kayıt temizdir.</summary>
    public string Suphe { get; private set; } = "";

    public OnayDurumu Durum { get; private set; }

    /// <summary>Biten molaların toplamı.</summary>
    public int MolaDakika { get; private set; }

    /// <summary>Devam eden molanın başlangıcı.</summary>
    public DateTime? MolaBaslangic { get; private set; }

    /// <summary>Molalar düşülmüş çalışma saati (4857, madde 68: ara dinlenmesi çalışmadan sayılmaz).</summary>
    public decimal Saat => Cikis is { } c ? Math.Max(0, Math.Round((decimal)(c - Giris).TotalHours - MolaDakika / 60m, 2)) : 0;

    public int CalisilanDakika => Cikis is { } c ? Math.Max(0, (int)(c - Giris).TotalMinutes - MolaDakika) : 0;

    public void CikisYap(DateTime zaman)
    {
        if (Cikis is not null) throw new IsKuraliException("Bu kaydın çıkışı zaten yapılmış.");
        if (zaman <= Giris) throw new IsKuraliException("Çıkış, girişten sonra olmalı.");
        if (zaman - Giris > TimeSpan.FromHours(24)) throw new IsKuraliException("Bir kayıt 24 saati geçemez.");
        if (MolaBaslangic is not null) MolaBitir(zaman);
        Cikis = zaman;
    }

    public void MolaBasla(DateTime zaman)
    {
        if (Cikis is not null) throw new IsKuraliException("Çıkış yapılmış; mola başlatılamaz.");
        if (MolaBaslangic is not null) throw new IsKuraliException("Mola zaten başlamış.");
        if (zaman < Giris) throw new IsKuraliException("Mola, girişten önce başlayamaz.");
        MolaBaslangic = zaman;
    }

    public void MolaBitir(DateTime zaman)
    {
        if (MolaBaslangic is not { } basla) throw new IsKuraliException("Devam eden mola yok.");
        if (zaman < basla) throw new IsKuraliException("Mola bitişi başlangıçtan önce olamaz.");
        MolaDakika += (int)Math.Round((zaman - basla).TotalMinutes);
        MolaBaslangic = null;
    }

    public void SupheEkle(string neden)
    {
        if (neden != "" && !Suphe.Contains(neden)) Suphe = Suphe == "" ? neden : $"{Suphe}; {neden}";
    }

    public void SupheTemizle() => Suphe = "";

    public void Onayla() => Sonuclandir(OnayDurumu.Onaylandi);

    public void Reddet() => Sonuclandir(OnayDurumu.Reddedildi);

    private void Sonuclandir(OnayDurumu yeni)
    {
        if (Durum != OnayDurumu.Bekliyor) throw new IsKuraliException("Yalnızca bekleyen kayıt sonuçlandırılabilir.");
        Durum = yeni;
    }
}

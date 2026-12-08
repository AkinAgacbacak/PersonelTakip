using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Giriş, çıkış ve mola. Personel kendisi için, yetkililer ekibi için işlem yapar.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class PuantajModulu : ListeModulu<GirisCikis>
{
    private readonly PdksServisi _pdks;
    private readonly Kullanici _kullanici;
    private readonly KendiIslemi _kendim;
    private readonly bool _yonetebilir;
    private readonly LookUpEdit _personel = Secim(nameof(Personel.AdSoyad), "Personel seçin");
    private readonly LookUpEdit _sube = Secim(nameof(Sube.Ad), "Şube seçin");

    public override string Baslik => "Giriş-Çıkış";

    public override string Simge => Simgeler.Giris;

    public PuantajModulu(Depolar depolar, PdksServisi pdks, Kullanici kullanici) : base(depolar)
    {
        _pdks = pdks;
        _kullanici = kullanici;
        _kendim = new KendiIslemi(depolar, pdks, kullanici);
        _yonetebilir = kullanici.Var(Yetki.PuantajYaz);

        ZamanCizgisi("Giris", "Giriş", k => k.Suphe != "" ? Tema.Kirmizi : k.Cikis is null ? Tema.Mavi : Tema.Yesil);
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Durum", "Durum");
        Kolon("Cikis", "Çıkış", "dd.MM HH:mm");
        Kolon("Saat", "Saat", "n2", toplam: true);
        Kolon("Sube.Ad", "Şube");
        Kolon("Yontem", "Yöntem");
        Kolon("MolaDakika", "Mola (dk)");
        Kolon("Mazeret", "Mazeret");
        Kolon("KonumDisiNedeni", "Konum Dışı");

        if (_yonetebilir) Kontrol(_personel);
        Kontrol(_sube);
        IslemDugmesi("Giriş Yap", IslemTuru.Giris, DugmeTuru.Mavi);
        IslemDugmesi("Çıkış Yap", IslemTuru.Cikis, DugmeTuru.Tehlike);
        IslemDugmesi("Mola Başla", IslemTuru.MolaBasla);
        IslemDugmesi("Mola Bitir", IslemTuru.MolaBitir);

        if (kullanici.Personel is not null)
        {
            UstDugme("QR Okut", () => CalistirAsync(() => _kendim.QrOkut(this)));
            UstDugme("Konum Dışı", () => CalistirAsync(_kendim.KonumDisi));
            SatirIslemi("Mazeret Ekle", k =>
            {
                if (k.Personel.Id != kullanici.Personel.Id) Mesaj.Uyar(this, "Yalnızca kendi kaydınıza mazeret ekleyebilirsiniz.");
                else if (KendiIslemi.MetinSor("Geç kalma mazereti", k.Mazeret) is { } m) Calistir(() => _pdks.MazeretEkle(k, m));
            });
        }
        if (_yonetebilir)
        {
            UstDugme("Elle Ekle", () =>
            {
                using var form = new GirisCikisForm(Depolar.Personeller.HepsiniGetir());
                if (form.ShowDialog(this) == DialogResult.OK)
                    Calistir(() => new PuantajServisi(Depolar.GirisCikislar).Ekle(form.Sonuc!));
            });
            SatirdaDugme("Onayla", DugmeTuru.Ana, Bekliyor, k => Calistir(() => { k.Onayla(); Depolar.GirisCikislar.Guncelle(k); }));
            SatirdaDugme("Reddet", DugmeTuru.Tehlike, Bekliyor, k => Calistir(() => { k.Reddet(); Depolar.GirisCikislar.Guncelle(k); }));
            SatirIslemi("Sil", k =>
            {
                if (Mesaj.Sil(this, "Seçili kayıt silinsin mi?")) Calistir(() => Depolar.GirisCikislar.Sil(k.Id));
            });
        }
        CiktiDugmeleri();
    }

    public override void Yenile()
    {
        _personel.Properties.DataSource = Depolar.Personeller.HepsiniGetir();
        _sube.Properties.DataSource = Depolar.Subeler.HepsiniGetir();
        _sube.EditValue ??= _kullanici.Personel?.Sube?.Id;
        base.Yenile();
    }

    protected override List<GirisCikis> Verileri() => Depolar.GirisCikislar.HepsiniGetir();

    private static bool Bekliyor(GirisCikis k) => k.Durum == OnayDurumu.Bekliyor;

    private void IslemDugmesi(string metin, IslemTuru tur, DugmeTuru gorunum = DugmeTuru.Normal) => UstDugme(metin, () => CalistirAsync(async () =>
    {
        var p = SecilenPersonel();
        if (p.Id == _kullanici.Personel?.Id) await _kendim.Yap(tur, IslemYontemi.KonumSecimi, _sube.GetSelectedDataRow() as Sube);
        else _pdks.Isle(p, tur, new IslemBilgisi(IslemYontemi.Elle, _sube.GetSelectedDataRow() as Sube));
    }), gorunum);

    private Personel SecilenPersonel() =>
        (_yonetebilir ? _personel.GetSelectedDataRow() as Personel : Depolar.Personeller.HepsiniGetir().FirstOrDefault())
        ?? throw new IsKuraliException("Önce personel seçin.");

    private static LookUpEdit Secim(string alan, string bosMetin)
    {
        var secim = new LookUpEdit { Width = 170 };
        secim.Properties.DisplayMember = alan;
        secim.Properties.ValueMember = nameof(Varlik.Id);
        secim.Properties.NullText = bosMetin;
        secim.Properties.Columns.Add(new LookUpColumnInfo(alan, bosMetin));
        return secim;
    }
}

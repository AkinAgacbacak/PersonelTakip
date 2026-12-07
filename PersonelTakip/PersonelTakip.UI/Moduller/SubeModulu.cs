using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Solda şubeler, ortada harita ve izinli alan, sağda seçili şubenin bilgileri.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class SubeModulu : ModulTabani
{
    private readonly ListBoxControl _liste = new() { Dock = DockStyle.Fill, ItemHeight = 42, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
    private readonly Harita _harita = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _bilgi = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical };
    private readonly FlowLayoutPanel _islemler = new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Tema.Kart, Padding = new Padding(0, 14, 0, 0)
    };

    public override string Baslik => "Şube Ayarları";

    public override string Simge => Simgeler.Konum;

    /// <param name="depolar">Kullanıcının depoları.</param>
    /// <param name="pdks">Okuyucu modunun kullandığı servis.</param>
    /// <param name="tamEkranAc">Tam ekran pencereyi gösterir ve kapanınca oturumu kapatır.</param>
    public SubeModulu(Depolar depolar, PdksServisi pdks, Action<Func<Form>> tamEkranAc) : base(depolar)
    {
        UstDugme("Şube Ekle", () => FormAc(null), DugmeTuru.Ana);
        _liste.SelectedIndexChanged += (_, _) => Goster();

        Islem("Düzenle", FormAc);
        Islem("QR Ekranı", s => tamEkranAc(() => new SubeQrForm(s)));
        Islem("Okuyucu Modu", s => tamEkranAc(() => new OkuyucuForm(pdks, s)));
        Islem("Sil", s =>
        {
            if (Mesaj.Sil(this, $"{s.Ad} silinsin mi?")) Calistir(() => Depolar.Subeler.Sil(s.Id));
        }, DugmeTuru.Tehlike);

        var liste = Grafik.Kartta("Şubeler", _liste);
        liste.Dock = DockStyle.Left;
        liste.Width = 240;
        var detay = Grafik.Kartta("Seçili Şube", _islemler);
        detay.Controls.Add(_bilgi);
        detay.Dock = DockStyle.Right;
        detay.Width = 260;
        Govde.Controls.Add(Grafik.Kartta("Konum ve İzinli Alan", _harita));
        Govde.Controls.Add(liste);
        Govde.Controls.Add(detay);
    }

    private Sube? Secili => _liste.SelectedItem as Sube;

    public override void Yenile()
    {
        var id = Secili?.Id;
        var subeler = Depolar.Subeler.HepsiniGetir();
        _liste.Items.Clear();
        _liste.Items.AddRange(subeler.ToArray());
        _liste.SelectedIndex = subeler.Count == 0 ? -1 : Math.Max(0, subeler.FindIndex(s => s.Id == id));
        Goster();
    }

    private void Goster()
    {
        _islemler.Enabled = Secili is not null;
        _harita.Goster(Secili);
        _bilgi.Text = Secili is not { } s ? "Henüz şube yok." :
            $"{s.Ad}\n\nPersonel: {Depolar.Personeller.HepsiniGetir().Count(p => p.Sube?.Id == s.Id)}\nİzinli uzaklık: {s.YaricapMetre} m\n"
            + (s.Konum is { } k ? $"Enlem: {k.Enlem:0.######}\nBoylam: {k.Boylam:0.######}" : "Konum: girilmemiş");
    }

    private void Islem(string metin, Action<Sube> islem, DugmeTuru tur = DugmeTuru.Normal)
    {
        var dugme = DugmeYap(metin, () => { if (Secili is { } s) islem(s); }, tur);
        dugme.Width = 210;
        dugme.Margin = new Padding(0, 0, 0, 8);
        _islemler.Controls.Add(dugme);
    }

    private void FormAc(Sube? sube)
    {
        using var form = new SubeForm(sube);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Calistir(() => { if (sube is null) Depolar.Subeler.Ekle(form.Sonuc); else Depolar.Subeler.Guncelle(form.Sonuc); });
    }
}

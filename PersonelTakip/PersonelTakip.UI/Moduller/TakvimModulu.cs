using DevExpress.XtraScheduler;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Reddedilmemiş izinleri aylık takvimde gösterir. Yalnızca okunur.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class TakvimModulu : ModulTabani
{
    private readonly SchedulerControl _takvim = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _kayitlar = new();
    private readonly HashSet<Appointment> _tatiller = [];
    private readonly Dictionary<Appointment, Action> _hedefler = [];

    public override string Baslik => "İzin Takvimi";

    public override string Simge => Simgeler.Takvim;

    public TakvimModulu(Depolar depolar) : base(depolar)
    {
        _takvim.DataStorage = _kayitlar;
        _takvim.ActiveViewType = SchedulerViewType.Month;
        _takvim.Start = DateTime.Today;
        VardiyaPlaniModulu.SaltOkunur(_takvim);
        VardiyaPlaniModulu.Baglantilar(_takvim, _hedefler);
        _takvim.AppointmentViewInfoCustomizing += (_, e) =>
        {
            if (!_tatiller.Contains(e.ViewInfo.Appointment)) return;
            e.ViewInfo.Appearance.BackColor = Cizim.Pastel(Tema.Kirmizi);
            e.ViewInfo.Appearance.ForeColor = Tema.Kirmizi;
        };
        Govde.Controls.Add(Grafik.Kartta("", _takvim));
    }

    public override void Yenile()
    {
        _kayitlar.Appointments.Clear();
        _tatiller.Clear();
        _hedefler.Clear();
        var bugun = DateTime.Today;
        foreach (var tatil in TatilTakvimi.Olustur(Depolar).Aralik(new DateTime(bugun.Year - 1, 1, 1), new DateTime(bugun.Year + 1, 12, 31)))
        {
            var kayit = _kayitlar.CreateAppointment(AppointmentType.Normal);
            // Yarım gün de tüm gün kutusu olur; saat yerine adın yanındaki "(yarım gün)" yazısı okunur.
            kayit.AllDay = true;
            kayit.Start = tatil.Gun;
            kayit.End = tatil.Gun.AddDays(1);
            kayit.Subject = tatil.ToString();
            _tatiller.Add(kayit);
            if (Gidilebilir<TatilModulu>()) _hedefler[kayit] = () => Git<TatilModulu>(m => { m.Ara(tatil.Ad); });
            _kayitlar.Appointments.Add(kayit);
        }
        foreach (var izin in Depolar.Izinler.HepsiniGetir().Where(i => i.Durum != OnayDurumu.Reddedildi))
        {
            var kayit = _kayitlar.CreateAppointment(AppointmentType.Normal);
            var saatlik = izin as SaatlikIzin;
            kayit.AllDay = saatlik is null;
            kayit.Start = izin.Baslangic + (saatlik?.BaslangicSaati ?? TimeSpan.Zero);
            kayit.End = saatlik is null ? izin.Bitis.AddDays(1) : izin.Bitis + saatlik.BitisSaati;
            kayit.Subject = $"{izin.Personel.AdSoyad} - {izin.Tur.Metin()} ({izin.Durum.Metin()})";
            kayit.LabelKey = (int)izin.Tur + 1;
            if (KaydaGidilebilir(izin)) _hedefler[kayit] = () => KaydaGit(izin);
            _kayitlar.Appointments.Add(kayit);
        }
    }
}

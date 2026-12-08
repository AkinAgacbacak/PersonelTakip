using DevExpress.XtraEditors;
using DevExpress.XtraScheduler;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Haftanın vardiyaları: her kutu bir vardiya ve o gün çalışacak kişiler. İzinliler listeden düşer.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class VardiyaPlaniModulu : ModulTabani
{
    private const string TumSubeler = "Tüm şubeler";

    private static readonly Font KutuFontu = Tema.Font(8.25F);

    private readonly SchedulerControl _plan = new() { Dock = DockStyle.Fill };
    private readonly SchedulerDataStorage _kayitlar = new();
    private readonly Dictionary<Appointment, Action> _hedefler = [];
    private readonly ComboBoxEdit _sube = new() { Width = 160, Name = "Şube" };
    private readonly LabelControl _aciklama = new() { AllowHtmlString = true, Padding = new Padding(8, 12, 4, 4) };
    private DateTime _pazartesi = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));

    public override string Baslik => "Vardiya Planı";

    public override string Simge => Simgeler.Hafta;

    public VardiyaPlaniModulu(Depolar depolar) : base(depolar)
    {
        _plan.DataStorage = _kayitlar;
        SaltOkunur(_plan);
        Baglantilar(_plan, _hedefler);
        _plan.Views.FullWeekView.Enabled = true;
        _plan.ActiveViewType = SchedulerViewType.FullWeek;
        _plan.Views.FullWeekView.ShowAllDayArea = false;
        _plan.Views.FullWeekView.VisibleTime = new TimeOfDayInterval(TimeSpan.Zero, TimeSpan.FromHours(24));
        _plan.Views.FullWeekView.TopRowTime = TimeSpan.FromHours(7);
        _plan.Views.FullWeekView.TimeScale = TimeSpan.FromMinutes(60);
        _plan.Views.FullWeekView.AppointmentDisplayOptions.StatusDisplayType = AppointmentStatusDisplayType.Never;
        _plan.Views.FullWeekView.AppointmentDisplayOptions.StartTimeVisibility = AppointmentTimeVisibility.Never;
        _plan.Views.FullWeekView.AppointmentDisplayOptions.EndTimeVisibility = AppointmentTimeVisibility.Never;
        _plan.DateNavigationBar.Visible = false;
        _plan.VisibleIntervalChanged += (_, _) => // Klavye veya fareyle haftadan çıkılırsa içerik de o haftaya geçer.
        {
            var gorunen = _plan.ActiveView.GetVisibleIntervals().Start.Date;
            if (IsHandleCreated && gorunen != _pazartesi && gorunen.DayOfWeek == DayOfWeek.Monday) HaftaDegistir(gorunen);
        };
        _plan.AppointmentViewInfoCustomizing += (_, e) =>
        {
            var tatil = (int)e.ViewInfo.Appointment.LabelKey == TatilEtiketi;
            e.ViewInfo.Appearance.BackColor = tatil ? Cizim.Pastel(Tema.Kirmizi) : VardiyaRengi((int)e.ViewInfo.Appointment.LabelKey);
            e.ViewInfo.Appearance.ForeColor = tatil ? Tema.Kirmizi : Color.White;
            e.ViewInfo.Appearance.Font = KutuFontu;
        };

        _sube.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _sube.EditValue = TumSubeler;
        _sube.SelectedIndexChanged += (_, _) => Doldur();
        Kontrol(_sube);
        UstDugme("Önceki", () => HaftaDegistir(_pazartesi.AddDays(-7)));
        UstDugme("Bu Hafta", () => HaftaDegistir(DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7))));
        UstDugme("Sonraki", () => HaftaDegistir(_pazartesi.AddDays(7)));
        UstDugme("Vardiya Ata", () =>
        {
            using var form = new AtamaForm(Depolar.Personeller.HepsiniGetir(), Depolar.Vardiyalar.HepsiniGetir());
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => new VardiyaServisi(Depolar).Ata(form.Sonuc));
        }, DugmeTuru.Ana);
        Kontrol(_aciklama);
        Govde.Controls.Add(Grafik.Kartta("", _plan));
    }

    /// <summary>Takvimden kayıt eklenmez ve değiştirilmez; kurallar servislerdedir.</summary>
    /// <summary>
    /// Kutular çift tıklanınca ilgili ekrana götürür (izin → izin kaydı, vardiya → atamalar). Üstüne gelince el imleci
    /// ve kutunun ayrıntısı ipucu olarak çıkar. Sözlüğü modül her yenilemede yeniden doldurur.
    /// </summary>
    public static void Baglantilar(SchedulerControl takvim, Dictionary<Appointment, Action> hedefler)
    {
        takvim.OptionsView.ToolTipVisibility = ToolTipVisibility.Always;
        takvim.MouseMove += (_, e) => takvim.Cursor = Hedef(e.Location) is null ? Cursors.Default : Cursors.Hand;
        takvim.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && Hedef(e.Location) is { } git) takvim.BeginInvoke(git);
        };

        Action? Hedef(Point yer) =>
            takvim.ActiveView.ViewInfo.CalcHitInfo(yer, false).ViewInfo is DevExpress.XtraScheduler.Drawing.AppointmentViewInfo kutu
            && hedefler.TryGetValue(kutu.Appointment, out var git) ? git : null;
    }

    public static void SaltOkunur(SchedulerControl takvim)
    {
        var o = takvim.OptionsCustomization;
        o.AllowAppointmentCreate = o.AllowAppointmentEdit = o.AllowAppointmentDelete = o.AllowAppointmentDrag
            = o.AllowAppointmentResize = o.AllowInplaceEditor = UsedAppointmentType.None;
        o.AllowDisplayAppointmentForm = AllowDisplayAppointmentForm.Never;
        takvim.PopupMenuShowing += (_, e) => e.Menu.Items.Clear();
        takvim.OptionsView.FirstDayOfWeek = FirstDayOfWeek.Monday;
        takvim.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
    }

    public override void Yenile()
    {
        _sube.Properties.Items.Clear();
        _sube.Properties.Items.Add(TumSubeler);
        _sube.Properties.Items.AddRange(Depolar.Subeler.HepsiniGetir().Select(s => s.Ad).ToArray());
        Doldur();
    }

    private void HaftaDegistir(DateTime pazartesi)
    {
        _pazartesi = pazartesi;
        Doldur();
    }

    private void Doldur()
    {
        var atamalar = Depolar.Atamalar.HepsiniGetir().ToLookup(a => a.Personel.Id);
        var izinler = Depolar.Izinler.HepsiniGetir().Where(i => i.Durum == OnayDurumu.Onaylandi && i is not SaatlikIzin).ToLookup(i => i.Personel.Id);
        var tatiller = TatilTakvimi.Olustur(Depolar);
        var personeller = Depolar.Personeller.HepsiniGetir()
            .Where(p => _sube.EditValue as string == TumSubeler || p.Sube?.Ad == _sube.EditValue as string).ToList();

        _plan.Start = _pazartesi;
        _plan.BeginUpdate();
        _kayitlar.Appointments.Clear();
        _hedefler.Clear();
        foreach (var gun in Enumerable.Range(0, 7).Select(i => _pazartesi.AddDays(i)))
        {
            // Tatilde vardiya çalışılmaz; yarım günde 13.00 sonrası kesilir (puantajla aynı kural).
            var tatil = tatiller.Bul(gun);
            var kesim = tatil is null ? DateTime.MaxValue : tatil.YarimGun ? gun.AddHours(Tatil.YarimGunSaati) : gun;
            if (tatil is not null)
            {
                var gunKaydi = _kayitlar.CreateAppointment(AppointmentType.Normal, kesim, gun.AddDays(1));
                gunKaydi.Subject = tatil.ToString();
                gunKaydi.LabelKey = TatilEtiketi;
                if (Gidilebilir<TatilModulu>()) _hedefler[gunKaydi] = () => Git<TatilModulu>(m => { m.Ara(tatil.Ad); });
                _kayitlar.Appointments.Add(gunKaydi);
            }
            var calisanlar = personeller.Where(p => !izinler[p.Id].Any(i => i.Baslangic <= gun && gun <= i.Bitis))
                .Select(p => (Kisi: p, Vardiya: VardiyaServisi.Bul(atamalar[p.Id], gun)))
                .Where(x => x.Vardiya is not null).GroupBy(x => x.Vardiya!.Id);
            foreach (var grup in calisanlar)
            {
                var v = grup.First().Vardiya!;
                if (v.BaslangicZamani(gun) >= kesim) continue;
                var bitis = v.BitisZamani(gun) < kesim ? v.BitisZamani(gun) : kesim;
                var kayit = _kayitlar.CreateAppointment(AppointmentType.Normal, v.BaslangicZamani(gun), bitis);
                kayit.Subject = $"{v.Ad} ({grup.Count()} kişi)";
                kayit.Description = string.Join(", ", grup.Select(x => x.Kisi.AdSoyad));
                kayit.LabelKey = v.Id;
                if (Gidilebilir<AtamaModulu>()) _hedefler[kayit] = () => Git<AtamaModulu>(m => { m.Suz("Vardiya", v.Ad); });
                _kayitlar.Appointments.Add(kayit);
            }
        }
        _plan.EndUpdate();
        _aciklama.Text = string.Join("   ", Depolar.Vardiyalar.HepsiniGetir().Select(v =>
            $"<color={ColorTranslator.ToHtml(VardiyaRengi(v.Id))}>■</color> {v.Ad.Replace("<", "")}"));
    }

    private const int TatilEtiketi = -1;

    private static Color VardiyaRengi(int id) => Tema.Dizi[Math.Max(0, id - 1) % Tema.Dizi.Length];
}

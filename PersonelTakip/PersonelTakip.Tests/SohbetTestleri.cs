using Microsoft.Extensions.AI;
using PersonelTakip.Core;
using PersonelTakip.Core.YapayZeka;

namespace PersonelTakip.Tests;

public class SohbetTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 29, 10, 0, 0);
    private readonly Depolar _d = BellekDeposu.Depolar();

    private Kullanici Hesap(string ad, Rol rol = Rol.Yonetici, Personel? personel = null)
    {
        var k = new Kullanici(ad, rol, personel, "x");
        _d.Kullanicilar.Ekle(k);
        return k;
    }

    private Personel Kisi(string ad, string soyad = "Örnek")
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = soyad, BirimUcret = 30000, IseGirisTarihi = new(2020, 1, 1) };
        _d.Personeller.Ekle(p);
        return p;
    }

    private SohbetGecmisi Gecmis(Kullanici k, DateTime? an = null) => new(_d.Yetkili(k).Sohbetler, k, () => an ?? Simdi);

    [Fact]
    public void Yonetici_yalnizca_kendi_sohbetini_gorur_ve_siler()
    {
        var (a, b) = (Hesap("a"), Hesap("b"));
        var s = Gecmis(a).Ekle(null, "Kim gelmedi?", "Kimse.")!;
        Gecmis(a).Ekle(s, "Peki dün?", "Bir kişi.");

        Assert.Equal(4, Assert.Single(Gecmis(a).Listele()).Mesajlar.Count);
        Assert.Empty(Gecmis(b).Listele());
        Gecmis(b).Sil(s.Id);
        Gecmis(b).HepsiniSil();
        Assert.Single(Gecmis(a).Listele());
        Gecmis(a).Sil(s.Id);
        Assert.Empty(_d.Sohbetler.HepsiniGetir());
    }

    [Theory]
    [InlineData(Rol.Personel)]
    [InlineData(Rol.InsanKaynaklari)]
    [InlineData(Rol.Muhasebe)]
    [InlineData(Rol.SubeYetkilisi)]
    [InlineData(Rol.DepartmanYoneticisi)]
    [InlineData(Rol.VardiyaAmiri)]
    public void Yonetici_disinda_sohbet_saklanmaz(Rol rol)
    {
        var g = Gecmis(Hesap("k", rol, Kisi("Ali")));
        Assert.False(g.Acik);
        Assert.Null(g.Ekle(null, "Soru", "Yanıt"));
        Assert.Empty(_d.Sohbetler.HepsiniGetir());
    }

    [Fact]
    public void Ortak_ornek_oturumda_sohbet_saklanmaz()
    {
        Assert.Null(Gecmis(new Kullanici("Örnek Yönetici", Rol.Yonetici)).Ekle(null, "Soru", "Yanıt"));
        Assert.Empty(_d.Sohbetler.HepsiniGetir());
    }

    [Fact]
    public void Rolu_dusen_kullaniciya_eski_sohbeti_acilmaz()
    {
        var k = Hesap("a");
        Gecmis(k).Ekle(null, "Soru", "Yanıt");
        var dusmus = new Kullanici("a", Rol.Personel, Kisi("Ali"), "x") { Id = k.Id };
        Assert.Empty(Gecmis(dusmus).Listele());
        Assert.Empty(_d.Yetkili(dusmus).Sohbetler.HepsiniGetir());
    }

    [Fact]
    public void Doksan_gun_konusulmayan_sohbet_silinir()
    {
        var k = Hesap("a");
        Gecmis(k, Simdi.AddDays(-91)).Ekle(null, "Eski", "Yanıt");
        Gecmis(k, Simdi.AddDays(-89)).Ekle(null, "Yeni", "Yanıt");
        Assert.Equal("Yeni", Assert.Single(Gecmis(k).Listele()).Baslik);
        SohbetGecmisi.EskileriSil(_d.Sohbetler, Simdi);
        Assert.Equal("Yeni", Assert.Single(_d.Sohbetler.HepsiniGetir()).Baslik);
    }

    [Fact]
    public void Yetkisi_olmayan_ornek_soru_onerilmez()
    {
        var p = Kisi("Ali");
        foreach (var rol in Enum.GetValues<Rol>())
        {
            var sorular = AsistanTarzi.Ornekler(new Kullanici("k", rol, p));
            Assert.NotEmpty(sorular);
            Assert.NotEmpty(AsistanTarzi.Yonerge(rol));
        }
        Assert.DoesNotContain(AsistanTarzi.Ornekler(new Kullanici("k", Rol.Personel, p)), s => s.Contains("departman") || s.Contains("ekib"));
        // Vardiya amirinin izin onay yetkisi yok.
        Assert.DoesNotContain(AsistanTarzi.Ornekler(new Kullanici("k", Rol.VardiyaAmiri, p)), s => s.Contains("bekleyen"));
        // Personel kaydı olmayan yöneticiye kendi izni sorulmaz.
        Assert.DoesNotContain(AsistanTarzi.Ornekler(new Kullanici("k", Rol.Yonetici)), s => s.Contains("iznim"));
    }

    [Fact]
    public void Bulunamayan_kisi_icin_yalnizca_gorulebilen_benzer_ad_onerilir()
    {
        var ben = Kisi("Can", "Taslak");
        Kisi("Ayşe");
        string Ara(Kullanici k) => System.Text.Json.JsonSerializer.Serialize(
            new AsistanAraclari(_d.Yetkili(k), k).PersonelAra("Ayşe Demir"),
            new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

        Assert.Contains("Ayşe Örnek", Ara(new Kullanici("y", Rol.Yonetici)));
        Assert.DoesNotContain("Ayşe Örnek", Ara(new Kullanici("p", Rol.Personel, ben)));
    }

    [Fact]
    public async Task Surdurulen_sohbet_son_mesajlarla_modele_gider()
    {
        var istemci = new SahteIstemci();
        var servis = new AsistanServisi(istemci, _d, new Kullanici("y", Rol.Yonetici), () => Simdi);
        servis.Yukle(Enumerable.Range(0, 30).Select(i => new SohbetMesaji(i % 2 == 0, $"m{i}")).ToList());
        await foreach (var _ in servis.SorAsync("yeni soru")) { }

        Assert.Equal(AsistanServisi.DevamMesaji + 2, istemci.Giden.Count);
        Assert.Equal(ChatRole.System, istemci.Giden[0].Role);
        Assert.Equal((ChatRole.User, "m10"), (istemci.Giden[1].Role, istemci.Giden[1].Text));
        Assert.Equal("yeni soru", istemci.Giden[^1].Text);
    }

    private sealed class SahteIstemci : IChatClient
    {
        public List<ChatMessage> Giden { get; private set; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Giden = messages.ToList();
            await Task.Yield();
            yield return new ChatResponseUpdate(ChatRole.Assistant, "tamam");
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose() { }
    }
}

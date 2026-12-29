namespace PersonelTakip.Core.YapayZeka;

/// <summary>
/// Role göre asistanın üslubu ve örnek soruları. Yalnızca anlatımı değiştirir;
/// hangi veriye ulaşılacağını her zaman <see cref="Depolar.Yetkili"/> ve araçlardaki yetki denetimi belirler.
/// </summary>
public static class AsistanTarzi
{
    public static string Yonerge(Rol rol) => rol switch
    {
        Rol.Yonetici => "Yöneticiye konuşuyorsun: önce sonucu söyle, sonra departman ya da şube karşılaştırması ve dikkat isteyen riski ekle.",
        Rol.InsanKaynaklari => "İK uzmanına konuşuyorsun: izin, devamsızlık ve bekleyen taleplere odaklan; atılacak adımı ilgili ekranla birlikte söyle.",
        Rol.Muhasebe => "Muhasebeciye konuşuyorsun: gün, saat, fazla mesai ve ücret sayılarını eksiksiz ver; yorum yapma.",
        Rol.SubeYetkilisi or Rol.DepartmanYoneticisi or Rol.VardiyaAmiri =>
            "Ekip sorumlusuna konuşuyorsun: kendi ekibinin bugünkü durumunu ve bekleyen işini kısa, uygulanabilir biçimde söyle.",
        _ => "Çalışana konuşuyorsun: sade, günlük dil kullan, teknik terim kullanma; yalnızca kendi izni, mesaisi ve puantajı hakkında yardımcı ol."
    };

    /// <summary>Boş sohbette görünen sorular. Yetkisi olmayan soru önerilmez.</summary>
    public static List<string> Ornekler(Kullanici k)
    {
        var sorular = k.Rol switch
        {
            Rol.Yonetici => new[]
            {
                (Yetki.PersonelGor, "Bugün departmanlarda devam durumu nasıl?"),
                (Yetki.PuantajGor, "Bu ay dikkat etmem gereken durumlar neler?"),
                (Yetki.PuantajGor, "Bu ay en çok geç kalan 5 kişi kim?"),
                (Yetki.IzinOnay, "Onay bekleyen talepler neler?")
            },
            Rol.InsanKaynaklari =>
            [
                (Yetki.IzinOnay, "Onay bekleyen izinler neler?"),
                (Yetki.PuantajGor, "Geçen hafta dikkat çeken bir devamsızlık var mı?"),
                (Yetki.PersonelGor, "Bugün departmanlarda devam durumu nasıl?")
            ],
            Rol.Muhasebe =>
            [
                (Yetki.PuantajGor, "Bu ay kişi başı fazla mesai kaç saat?"),
                (Yetki.BordroGor, "Departmanların aylık maaş toplamı ne kadar?"),
                (Yetki.PuantajGor, "Bu ay devamsızlığı olan kimler var?")
            ],
            Rol.SubeYetkilisi or Rol.DepartmanYoneticisi or Rol.VardiyaAmiri =>
            [
                (Yetki.PuantajGor, "Ekibimde bugün kim gelmedi?"),
                (Yetki.IzinOnay, "Onayımı bekleyen talepler neler?"),
                (Yetki.PuantajGor, "Bu ay ekibimde en çok geç kalan kim?")
            ],
            _ => Array.Empty<(Yetki, string)>()
        };
        var liste = sorular.Where(s => k.Var(s.Item1)).Select(s => s.Item2).ToList();
        if (k.Personel is not null)
        {
            liste.Add("Kaç gün yıllık iznim kaldı?");
            if (k.Rol == Rol.Personel) liste.AddRange(["Bu ay kaç saat çalıştım?", "Bu ay geç kaldığım gün var mı?"]);
        }
        return liste;
    }
}

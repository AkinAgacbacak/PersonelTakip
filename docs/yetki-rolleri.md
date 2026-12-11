# Görev rolleri ve yetkiler

Her kullanıcı hesabının bir **rolü** vardır. Rol iki şeyi belirler:

- **Yetki**: hangi işleri yapabildiği (personel ekleme, izin onayı, bordro görme…).
- **Kapsam**: kimin verisine ulaştığı (yalnızca kendisi, departmanı, şubesi, herkes).

Tablo tek yerde tanımlıdır: `PersonelTakip.Core/Yetki.cs` → `YetkiProfili`. Menü, düğmeler, sütunlar ve depolar buradan okur;
yetki yalnızca ekranda gizlenmez, veri katmanında (`Depolar.Yetkili`) de uygulanır.

## Roller

| Rol | Kapsam | Ne yapar |
|---|---|---|
| Yönetici | Herkes | Her şey: tanımlar (şube, vardiya, tatil), cihazlar, entegrasyon, ayarlar, bütün hesaplar. |
| İnsan kaynakları | Herkes | Bütün personel: kayıt, silme, özlük, izin/mesai onayı, zimmet, bordro, hesaplar. Sistem ayarları ve yönetici hesapları hariç. |
| Muhasebe | Herkes | Ücret, IBAN (özlük), puantaj, bordro ve raporları **okur**; hiçbir kaydı değiştirmez, onay vermez. |
| Şube müdürü | Kendi şubesi | Personel ekler/düzenler, izin ve mesai onaylar, giriş-çıkış düzeltir, vardiya ve zimmet verir, özlük tutar, bordroyu görür, personel/vardiya amiri hesabı açar. |
| Departman müdürü | Kendi departmanı (bütün şubelerde) | Ekibinin izin ve mesaisini onaylar, vardiya atar, puantaj ve raporları görür. Kayıt açmaz, maaş ve özlük görmez. |
| Vardiya amiri | Kendi şubesi | Giriş-çıkış düzeltir, şüpheli kayıtları kapatır, vardiya atar, puantajı görür. İzin/mesai onaylamaz. |
| Personel | Kendisi | Kendi giriş-çıkışı, izin ve mesai talebi, bordrosu, zimmetleri. |

## Yetki tablosu

| Yetki | Yön. | İK | Muh. | Şube | Dept. | Vard. | Pers. |
|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
| Personeli görür | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | |
| Personel ekler / düzenler | ✓ | ✓ | | ✓ | | | |
| Personel siler | ✓ | ✓ | | | | | |
| Özlük görür (TC, IBAN, evrak) | ✓ | ✓ | ✓ | ✓ | | | |
| Özlük yazar | ✓ | ✓ | | ✓ | | | |
| İzin onaylar | ✓ | ✓ | | ✓ | ✓ | | |
| Mesai onaylar | ✓ | ✓ | | ✓ | ✓ | | |
| Puantaj görür | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | |
| Giriş-çıkış düzeltir | ✓ | ✓ | | ✓ | | ✓ | |
| Vardiya atar | ✓ | ✓ | | ✓ | ✓ | ✓ | |
| Zimmet verir | ✓ | ✓ | | ✓ | | | |
| Bordro / ücret görür | ✓ | ✓ | ✓ | ✓ | | | |
| Özet ve raporlar | ✓ | ✓ | ✓ | ✓ | ✓ | | |
| Hesap açar, şifre sıfırlar | ✓ | ✓ | | ✓ | | | |
| Sistem tanımları ve ayarlar | ✓ | | | | | | |

Personel rolü tabloda boş görünür çünkü yalnızca **kendi** kayıtlarına ulaşır; bunun için ayrı yetki gerekmez.

## Kurallar

1. **Kimse kendi talebini onaylayamaz.** Şube müdürü kendi iznini onaylayamaz, kendi personel kaydını düzenleyemez; bunu üstü yapar.
2. **Kimse kendinden yetkili hesap açamaz.**
   - Yönetici: bütün roller (yönetici hesabı yalnızca Kullanıcılar ekranından).
   - İK: personel, vardiya amiri, departman müdürü, şube müdürü, muhasebe.
   - Şube müdürü: personel, vardiya amiri.
3. **Ücret yalnızca bordro yetkisiyle görünür.** Departman müdürü ve vardiya amiri Personel listesinde ücret sütunlarını, Raporlar'da maaş grafiğini görmez.
   Bordro yetkisi olmayan herkes menüde yalnızca "Benim → Bordrom" ekranını görür; orada sadece kendi bordrosu vardır.
4. **Kapsam kişide tanımlı olmalı.** Şube müdürü ve vardiya amirinin şubesi, departman müdürünün departmanı yoksa hesap açılmaz.
5. **Benzersizlik kapsam dışına da bakar.** Şube müdürü Ankara'daki hesabı görmez ama aynı kullanıcı adı ya da TC ile kayıt da açamaz.
6. **Genel bildirimler** (SGK hatırlatması gibi alıcısız olanlar) yalnızca bütün personelden sorumlu olanlara (yönetici, İK) gider.
7. **Reddedilen kayıt yarım kalmaz.** Sihirbazda verilemeyecek bir rol seçilirse personel de kaydedilmez.

## Ünvandan rol önerisi

Yeni personel sihirbazı ve "Hesap Aç" ekranı, özlükteki ünvana (ve departmana) bakarak rol önerir. Öneri yalnızca başlangıçtır; hesabı açan değiştirebilir.
Kurallar sırayla denenir:

| Ünvanda geçen | Önerilen rol |
|---|---|
| genel müdür | Yönetici |
| insan kaynak, ik uzman, personel uzman, özlük | İnsan kaynakları |
| muhasebe, bordro, finans, mali işler | Muhasebe |
| şube müdür, şube sorumlu, mağaza müdür, bölge müdür | Şube müdürü |
| vardiya amir, vardiya sorumlu, ustabaşı, formen, şef, ekip/takım lider | Vardiya amiri |
| müdür, yönetici, direktör, koordinatör, sorumlusu | Departman müdürü |
| (hiçbiri) | Personel |

Örnek: "Satış Müdürü" → departman müdürü; "Depo Şefi" → vardiya amiri; "Yazılım Uzmanı" → personel.
Önerilen rol, açanın verebileceği roller arasında değilse öneri uygulanmaz.

## Denemek için

Debug derlemede giriş ekranındaki **Örnek Rol** düğmesi her rolle (şifresiz) oturum açar; uygun şubesi/departmanı olan bir örnek personel seçilir.
Testler: `PersonelTakip.Tests/YetkiTestleri.cs`.

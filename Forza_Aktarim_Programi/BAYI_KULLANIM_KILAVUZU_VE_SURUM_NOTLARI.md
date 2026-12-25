# Forza Aktarım Programı v2.8.2 — Bayi Kullanım Kılavuzu ve Sürüm Geçmişi

> **Yayın Tarihi:** 17 Aralık 2026 | **Sürüm:** `v2.8.2`  
> **Kapsam:** Vega ERP (Arctos / A5 / VegaWin) → Forza ERP (**Bulut Web Servis API** & **Doğrudan SQL Insert**), **Vepos Eşleştirme**, **Şefim POS Aktarımı** ve **Mutabakat Kontrol**

---

## 1. Hangi Aktarım Yöntemini Seçmeliyim?

Programda iki farklı aktarım yöntemi bulunur. Müşterinin Forza kurulum yapısına göre doğru yöntemi seçiniz:

| Özellik / Senaryo | 🌐 Web Servis (Forza API) | 🗄️ Doğrudan SQL Insert |
| :--- | :--- | :--- |
| **Ne Zaman Kullanılır?** | Müşteri **Forza Bulut** kullanıyorsa veya Forza SQL sunucusuna dışarıdan port açık değilse (sadece `https://...:8805` API adresi varsa). | Vega SQL ve Forza SQL aynı yerel ağdaysa / aynı SQL Server üzerindeyse. |
| **Gerekli Bağlantı Bilgisi** | Kaynak Vega SQL bağlantısı + Forza API URL, Kullanıcı Adı ve Şifresi (`Admin`). | Hem Vega SQL hem Forza SQL veritabanı erişimi. |
| **Aktif Modüller** | **11 Temel Kart ve Devir Modülü** otomatik seçili gelir; diğer modüller gri (pasif) kilitlenir. | **Tüm 21 Modül** (Faturalar, Belgeler, Kasa/Banka Hareketleri dahil) serbestçe seçilebilir. |
| **Mükerrer Kayıt Koruması** | Tam otomatik: Kart varsa günceller, devir fişi varsa tekrar açmaz (atlar). | `FORZA=1` işaretlemesi ve kod kontrolü ile çalışır. |

---

## 2. Adım Adım Aktarım Rehberi (Bayi Saha Uygulaması)

### Adım 1: Aktarım Öncesi Veri Sağlık Kontrolü (Önerilen)
Aktarıma başlamadan önce Vega veritabanındaki olası bozuk kayıtları temizlemek için:
1. **Arctos/A5 Db** kutusundan müşterinin Vega veritabanını seçip **Firma Seç** butonuna basın.
2. **Vega Dönem** listesinden aktarılacak firma ve dönemi (ör. `FIRMA|2026`) seçin.
3. Sarı renkli **`🔍 Hatalı Belge & Çarpan Kontrol`** butonuna tıklayın:
   - **Birim Çarpanı 0 veya Boş Olan Stoklar:** Tek tıkla tümünü `CARPAN = 1` olarak onarın.
   - **Kuru 0 Olan Belgeler:** Tek tıkla tümünü `KUR = 1` olarak onarın.
   - **Stok Kodu / Cari Kodu Boş Kayıtlar veya Miktarı 0 Hareketler:** Listeden kontrol edip gerekirse Excel'e aktarın.

---

### Adım 2A: 🌐 Web Servis (Forza API) ile Bulut Aktarımı
Forza SQL veritabanına doğrudan erişim olmayan **Bulut Forza** müşterilerinde bu adımları izleyin:

1. **API Bağlantısını Kontrol Edin:**
   - Sol menüden **`Forza API Bağlantısı`** (veya **`App.config Ayarları`**) sekmesine geçin.
   - **API URL** (ör. `https://forza.vegayazilim.com.tr:8805`), **Kullanıcı Adı** ve **Şifre** bilgilerini girip bağlantı testini yapın (yeşil **Bağlandı** durumunu görün).
2. **Kaynak ve Hedef Seçimi:**
   - **`Veri Aktarımı`** ekranına dönün.
   - **Yöntem** bölümünden **`🌐 Web Servis (Forza API)`** seçeneğini işaretleyin.
   - **Arctos/A5 Db** ve **Vega Dönem** seçiminizi yapın.
   - **Forza Firma** açılır listesinden hedef Forza firmasını seçin (liste API'den otomatik dolar; boşsa yanındaki **Firma Seç** butonuna basın).
3. **Devir Tarihi ve Firma Bazlı Seçeneği:**
   - **Devir Tarihi:** Hangi tarihe kadar olan stok, cari ve banka bakiyelerinin devir fişi olarak toplanacağını seçin (ör. `31.12.2026`).
   - **Firma Bazlı Kutucuğu:**
     - **İşaretsiz bırakılırsa (Önerilen - Genel Kart):** Açılan Stok ve Cari kartlar Forza'daki tüm grup firmalarında ortak görünür ve kart içerikleri her firmada dolu açılır.
     - **İşaretlenirse:** Stok, Cari ve Depo kartları yalnızca seçili Forza firmasına (`BusinessProducts` / `BusinessCustomers`) bağlanır.
4. **Otomatik Seçilen 13 API Modülü:**
   API yöntemine geçtiğinizde aşağıdaki 13 modül **otomatik işaretli** gelir (istediğinizin işaretini kaldırabilirsiniz, gri olan diğer 8 modül API modunda kapalıdır):
   1. `Kullancilar` *(Vega kullanıcılarını Forza'ya açar/günceller)*
   2. `Depolar` *(Vega depolarını açar/günceller)*
   3. `Subeler/Kasalar` *(Şube ve kasa kartlarını açar)*
   4. `Bankalar` *(Banka hesaplarını IBAN ve hesap numarasıyla açar/günceller)*
   5. `Cariler Genel` *(Cari kartlar, adresler, vergi bilgileri ve **Özel Kod 1..7** kategorilerini aktarır)*
   6. `Stoklar Genel` *(Stok kartları, birimler, barkodlar, **Özel Kod 1..20**, **Satış Fiyatı 1..6**, **Alış Fiyatı** ve **Maliyet** bilgilerini aktarır)*
   7. `Stok Devir` *(Seçili devir tarihine kadar olan net depo envanterini depo bazında **Stok Devir Giriş / Çıkış Fişi** olarak aktarır)*
   8. `Cari Devir` *(Seçili devir tarihine kadar olan net cari borç/alacak bakiyelerini döviz/TL bazında **Giriş/Çıkış Bordrosu (Devir)** olarak aktarır)*
   9. `Banka Devir` *(Banka hesap bakiyelerini **Banka Gelir / Gider Bordrosu** olarak aktarır)*
   10. `Çek Devir` *(Portföydeki müşteri çeklerini `STATUS=1` **Evrak Devir Giriş Bordrosu** + **Portföyde** durumu ile aktarır)*
   11. `Senet Devir` *(Portföydeki müşteri senetlerini `STATUS=8` **Evrak Devir Giriş Bordrosu** + **Portföyde** durumu ile aktarır)*
   12. `Visa Devir` *(Tahsil edilmemiş POS / kredi kartı sliplerini `IZAHAT=4, STATUS=27` **Evrak Devir Giriş Bordrosu** + **Tahsil Edilecek** durumu ile aktarır)*
   13. `Kalan Siparişler` *(Açık `AK=0` alınan ve verilen siparişlerin — e-ticaret siparişleri dahil — yalnızca sevk edilmemiş **kalan miktarlarını** Forza **Alınan / Verilen Sipariş** olarak aktarır)*
5. **Aktarımı Başlatma ve Onay:**
   - **`🚀 Web Servis ile Aktar`** butonuna basın.
   - Ekrana gelen **Aktarım Başlatma Onayı** penceresinde Kaynak DB, Dönem, Hedef Firma, Devir Tarihi ve Seçilen Modülleri kontrol edip **Evet**'e basın.
   - Alt kısımdaki **Canlı İşlem Logu** panelinden ilerlemeyi takip edin.

---

### Adım 2B: 🗄️ Doğrudan SQL Insert ile Yerel Sunucu Aktarımı
Forza SQL Server aynı ağdaysa:
1. Sol menüden **`SQL Bağlantısı`** ekranından SQL Server bağlantısını kaydedin.
2. **`Veri Aktarımı`** ekranında **`🗄️ Doğrudan SQL Insert`** seçeneğini işaretleyin (varsayılan olarak seçili gelir).
3. Hem **Arctos/A5 Db + Vega Dönem** hem de **Forza Db + Forza Firma** seçimlerini yapın.
4. Sağdaki listeden aktarmak istediğiniz modülleri seçip **`🚀 SQL ile Aktar`** butonuna basın.
5. İşlem tamamlandığında program Forza Redis önbelleğini otomatik temizler; gerekirse üst bardaki **`⚡ Redis Temizle`** butonunu da kullanabilirsiniz.

---

## 3. Sık Sorulan Sorular ve Saha İpuçları (Bayi Notları)

- **Soru: Aktarımı yanlışlıkla iki kez çalıştırırsam kayıtlar çiftlenir mi?**  
  **Cevap:** Hayır. API aktarımında tüm kartlar (Stok, Cari, Banka, Depo, Şube/Kasa, Kullanıcı) varsa güncellenir veya atlanır. Devir fişleri, bordroları (`SDGF...`, `CDGF...`, `BDGF...`, `CEKD...`, `SEND...`, `VISD...`) ve **Kalan Siparişler** fiş/sipariş numarası ve cari/döviz anahtarıyla kontrol edilir; daha önce aktarılmışsa `"zaten mevcut, atlandı"` bilgisi verir ve çift kayıt oluşturmaz.

- **Soru: Sadece "Stok Devir", "Çek/Visa Devir" veya "Kalan Siparişler" seçtim ama ilgili Depo veya Banka henüz Forza'da açılmamış, hata verir mi?**  
  **Cevap:** Vermez. `v2.8.0` ile birlikte Stok Devir ve Kalan Siparişler sırasında eksik depo varsa, Çek/Visa/Banka Devir sırasında eksik banka varsa program ilgili Depo veya Banka kartını Forza'da **otomatik oluşturur** ve kaydı kesintisiz işler. *(Not: Stok Devir ve Kalan Siparişler'den önce `Stoklar Genel`, Cari/Çek/Senet/Visa Devir ve Kalan Siparişler'den önce `Cariler Genel` aktarılmış olmalıdır.)*

- **Soru: Vega'da müşterinin senet veya çekinde Takip No, Belge No ya da Keşide Yeri boş bırakılmışsa ne olur?**  
  **Cevap:** Forza Web API bu alanları zorunlu tutar. Program boş bırakılan Takip No / Belge No alanlarını birbirinden veya hareket numarasından, boş bırakılan Keşide Yeri / Şehir alanını ise `"MERKEZ"` olarak otomatik tamamlar; aktarım hataya düşmez.

- **Soru: Forza Web arayüzünde stok listesinde görünen eski bir stoğun içine girince kart boş açılıyorsa sebebi nedir?**  
  **Cevap:** Kart daha önce farklı bir firmaya **"Firma Bazlı"** (`BusinessProducts`) olarak bağlanmışsa diğer firmalarda içi boş görünür. **`Firma Bazlı`** kutucuğunun işaretini kaldırıp **`Stoklar Genel`** modülünü bir kez çalıştırdığınızda program eski firma kısıtlarını otomatik kaldırır ve tüm stok kartları her firmada dolu açılır.

- **Soru: Müşteride Vepos (Market/Mağaza POS) veya Şefim Restoran POS var, nasıl eşleştirilir?**  
  **Cevap:**
  - **Vepos için:** Sol menüdeki **`Forza Vepos Eşleme`** ekranından hem **Stok (`Products ↔ TBLSPOSSTOKLAR`)** hem **Cari (`Customers ↔ TBLSPOSCARILER`)** kodlarını karşılaştırıp tek tıkla **ID Swap** yapabilirsiniz.
  - **Şefim POS için:** Sol menüdeki **`Şefim POS Aktarımı`** ekranından şube, menü ürünleri, porsiyon/seçenek (`Choice1/Choice2`) ve ekstra malzemeleri (`Options`) Forza'ya aktarabilirsiniz.

- **Soru: Aktarım sonrası rakamları nasıl kontrol ederim?**  
  **Cevap:**
  - Sol menüdeki **`Mutabakat Kontrol`** ekranından Vega ve Forza bakiyelerini karşılaştırabilirsiniz.
  - Her aktarım kendi tarih-saatli klasörüne detaylı log yazar. Sağ alttaki **`📁 Log Klasörünü Aç`** veya **`📊 Excel'e Aktar`** butonlarıyla tüm işlem raporunu alabilirsiniz.

---

## 4. Sürüm Geçmişi (Changelog)

### 🟢 Sürüm v2.8.2 *(17 Aralık 2026 — Güncel Sürüm)*
- **[DÜZELTME] SQL Cari Devir & Banka Devir:** SQL modunda `Cari Devir` artık doğru şekilde `CariBakiye` metodunu çalıştırır; eksik olan `Banka Devir` bloğu hem SQL hem API için eklendi.
- **[YENİ] API Bağlantıları Tamamlandı:** Web Servis (API) modunda `Kullanıcılar`, `Banka Devir`, `Çek Devir` ve `Senet Devir` doğrudan gerçek Forza API metotlarına bağlandı.
- **[DÜZELTME] API Mutabakat Sayfalama:** Cari, Stok ve Belge API mutabakatlarındaki 10.000 / 3.000 kayıt sınırı kaldırılarak 500 sayfaya kadar tam sayfalamalı hale getirildi.
- **[DÜZELTME] Otomatik Servis Kilidi:** Aktarım devam ederken zamanlayıcının ikinci bir görevi üst üste başlatmasını engelleyen `_aktarimDevamEdiyor` kilidi eklendi.

### 🔵 Sürüm v2.8.0 *(13 Aralık 2026)*
- **[YENİ] Tam Kapsamlı Forza Web Servis (REST API) Aktarım Motoru:**
  - `Kullanıcılar`, `Depolar`, `Şubeler/Kasalar`, `Bankalar`, `Cariler Genel`, `Stoklar Genel`, `Stok Devir`, `Cari Devir`, `Banka Devir`, `Çek Devir`, `Senet Devir`, `Visa Devir` ve `Kalan Siparişler` olmak üzere **13 modül** doğrudan Forza Web API üzerinden çalışacak şekilde tamamlandı.
  - Yöntem olarak **Web Servis (Forza API)** seçildiğinde bu 13 modül otomatik işaretli gelir, SQL'e özel diğer 8 modül gri/kilitli kalır. **Doğrudan SQL Insert** seçildiğinde tüm 21 modül normal şekilde açılır.
- **[YENİ] Stok & Cari Özel Kod, Birim, Barkod ve Fiyat Listesi Aktarımı (API):**
  - Stok `KOD1..KOD20` ve Cari `KOD1..7` özel kodlarının Forza Kategori Etiketleri ve Kategorileri altında otomatik oluşturulup kartlara bağlanması sağlandı.
  - Stok birimlerine ait `SATISFIYATI1..6`, `ALISFIYATI` ve `MALIYET` alanlarının Forza varsayılan fiyat listelerine aktarımı ve güncellenmesi eklendi.
  - Genel (Firma Bazlı olmayan) aktarımlarda eski firma bağlantılarını (`BusinessProducts` / `BusinessCustomers`) otomatik temizleyerek kartların Forza arayüzünde boş açılmasını önleyen koruma eklendi.
- **[YENİ] Akıllı Devir Korumaları (Stok, Cari, Banka, Çek, Senet, Visa) ve Kalan Siparişler:**
  - Devir ve sipariş aktarımı sırasında Forza'da bulunmayan **Depo**, **Birim** ve **Banka** kartlarının otomatik açılması sağlandı.
  - Çek ve Senet devirlerinde boş gelen `TAKIPNO`, `BELGENO`, `KESIDEYERI`/`SEHIR` alanları için otomatik tamamlama; Visa/POS devirlerinde (`IZAHAT=4, STATUS=27`) **Tahsil Edilecek** durum hareketi eklendi.
  - **Kalan Siparişler** modülünde açık (`AK=0`) alınan ve verilen siparişlerin (e-ticaret siparişleri dahil) yalnızca sevk edilmemiş kalan miktarlarının orantılı tutar/KDV hesabıyla aktarılması sağlandı.
  - Hem SQL hem API modunda Stok Devir ve Cari Devir bakiye hesaplama, tarih aralığı (`23:59:59`) ve mükerrer kayıt kontrolleri düzeltildi.
- **[PERFORMANS] Yüksek Hızlı Paralel API Mimarisi:**
  - 16 kanallı paralel işleme, 128 bağlantı havuzu, toplu cari sayfalama önbelleği, genel barkod çakışma önbelleği ve asenkron arayüz loglama ile büyük veritabanlarında aktarım hızı birkaç kat artırıldı.
  - Aktarım başlatılmadan önce tüm seçimleri özetleyen **Aktarım Başlatma Onayı** penceresi eklendi.
- **[YENİ] Vepos Cari Eşleştirme & Veri Güvenliği:**
  - `Forza Vepos Eşleme` modülüne Stokların yanı sıra **Cari Eşleştirme (`Customers ↔ TBLSPOSCARILER`)** eklendi.
  - SQL aktarımlarında tek tırnak (`'`) karakteri kaçırma ve `KUR = 0` gelen hareketlerde sıfıra bölünme koruması eklendi.

### 🔵 Sürüm v2.7.3 *(25 Kasım 2026)*
- **[YENİ] Hatalı Belge & Stok Birim Çarpan Kontrolü ve Otomatik Onarım:**
  - `TBLBIRIMLEREX` tablosunda çarpanı `0` veya `NULL` olan stokları tespit edip tek tıkla `1` yapma.
  - Vega belge tablolarında satırsız belgeleri, kuru `0` olan belgeleri, miktar=`0` hareketleri ve tanımsız cari/stok bağlantılarını tek ekranda listeleme, onarma ve Excel'e aktarma.

### 🔵 Sürüm v2.7.2 *(19 Kasım 2026)*
- **[DÜZELTME]** Forza ↔ Vepos ID Swap işleminde mükerrer stok kodlarından kaynaklanan `#TmpVeposSwap` anahtar hatası giderildi.
- **[DÜZELTME]** Şefim POS ürün seçenekleri (`ProductChoices` / `ProductOptions`) aktarımındaki boş (`null`) tam sayı dönüşüm hatası giderildi.
- **[YENİ]** Aktarım sonunda otomatik çalışan entegre **Redis Önbellek Temizleme (`⚡ Redis Temizle`)** özelliği eklendi.

### 🔵 Sürüm v2.6.0 *(17 Kasım 2026)*
- **[YENİ]** **Şefim Restoran POS Aktarım Modülü** (Şubeler, Menü Ürünleri, Porsiyon Seçenekleri ve Ekstra Malzemeler) ve program içi **Sürüm Geçmişi** ekranı eklendi.

### 🔵 Sürüm v2.5.0 *(17 Kasım 2026)*
- **[YENİ]** **Forza ↔ Vepos Ürün Eşleştirme, ID Swap ve Değişiklik Log Raporu** (`VeposLogForm`) eklendi.

### 🔵 Sürüm v2.4.0 *(9 Kasım 2026)*
- **[YENİ]** **Mutabakat Kontrol Raporlama Motoru** ve canlı SQL sorgu görüntüleyici eklendi.

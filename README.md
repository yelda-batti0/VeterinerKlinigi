# 🐾 VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Sakarya Üniversitesi **Web Programlama** dersi dönem projesi.

| | |
|---|---|
| **Öğrenci** | Yelda Battı — `B241200023` | 
| **Ders Grubu** | 1. Öğretim A Grubu |
| **Github Bağlantısı** | https://github.com/yelda-batti0/VeterinerKlinigi.git
| **Teknolojiler** | ASP.NET Core MVC (.NET 10), Entity Framework Core (Code First), SQL Server, ASP.NET Core Identity, AutoMapper, Bootstrap 5, jQuery, Chart.js, Swagger, Model Context Protocol (MCP) |

Evcil hayvan sahiplerinin klinik / hizmet / hekim seçerek online randevu alabildiği; hekimlerin randevuları onaylayıp muayene notu girdiği; yöneticinin tüm sistemi yönettiği bir web uygulaması. Uygulama ayrıca bir **REST API** ve yapay zekâ asistanlarının bağlanabildiği bir **MCP sunucusu** sunar. MVC, API ve MCP **aynı servis katmanını** (`IRandevuService`) kullanır.

---

## İçindekiler
1. [Roller](#roller)
2. [Özellikler](#özellikler)
3. [ER Diyagramı](#er-diyagramı)
4. [Kurulum](#kurulum)
5. [Test Hesapları](#test-hesapları)
6. [REST API](#rest-api)
7. [MCP Sunucusu](#mcp-sunucusu)
8. [Güvenlik ve Yetkilendirme](#güvenlik-ve-yetkilendirme)
9. [Ekran Görüntüleri](#ekran-görüntüleri)

---

## Roller

| Rol | Yetkiler |
|---|---|
| **Admin** | Klinik, hizmet, veteriner, uzmanlık alanı ve çalışma saatleri yönetimi; tüm randevuları görme, onaylama, reddetme, düzenleme, silme; istatistik paneli (dashboard) |
| **Veteriner** | Kendi hekim paneli; yalnızca kendi randevularını görme, onaylama/reddetme; muayene notu girerek randevuyu tamamlama; hastanın aşı ve muayene geçmişini görme |
| **Üye** | Evcil hayvan ve aşı kaydı yönetimi; randevu alma, güncelleme, iptal; muayene notlarını görme; yapay zekâ (MCP) erişim anahtarı oluşturma |

---

## Özellikler

### CRUD işlemleri
- **Klinik**: çalışma saatleri, benzersiz ad kontrolü, bağlı kayıt varken silme engeli
- **Hizmet**: kliniğe bağlı, süre ve ücret bilgisi
- **Veteriner**: kullanıcı hesabıyla birlikte oluşturulur (Veteriner rolü), hizmet ve uzmanlık atamaları, haftalık müsaitlik (çalışma saatleri)
- **Evcil Hayvan**: fotoğraf yükleme (jpg/png/webp, en fazla 2 MB), tür / ırk / doğum tarihi / kilo
- **Aşı Kaydı**: yapılma ve sonraki doz tarihleri, türe göre aşı önerileri, gecikmiş doz uyarısı
- **Randevu**: adım adım randevu sihirbazı (klinik → hizmet → hekim → gün → saat)

### Randevu kuralları (servis katmanında)
- 15 dakikalık saat dilimleri, hizmet süresi kadar yer ayrılır
- **Çakışma kontrolü**: aynı hekimde ve aynı hayvanda üst üste binen randevu oluşturulamaz (`baslangic < digerBitis && bitis > digerBaslangic`), işlem `Serializable` transaction içinde yapılır
- Yalnızca hekimin çalışma saatleri ve kliniğin açık olduğu saatler içinde randevu verilir
- Geçmiş tarihe randevu alınamaz
- **Onay mekanizması**: yeni randevu `Bekliyor` durumunda başlar; admin veya ilgili hekim onaylar / reddeder. Üye randevuyu güncellerse randevu tekrar onaya düşer
- **Muayene notu**: hekim yalnızca onaylanmış ve günü gelmiş randevuyu not girerek `Tamamlandı` durumuna geçirebilir; not, üyenin randevu detayında görünür

Randevu durumları: `Bekliyor → Onaylandı → Tamamlandı`, ayrıca `Reddedildi` ve `İptal Edildi`.

### Diğer
- Admin **Dashboard**: KPI kartları, randevu trendi (çizgi), durum dağılımı (halka), gün × saat yoğunluk ısı haritası, hizmet / ciro / tür / hekim grafikleri (Chart.js)
- İstemci (jQuery Validation) ve sunucu (DataAnnotations + servis kuralları) tarafı doğrulama
- Sıkça Sorulan Sorular (sohbet görünümlü), animasyonlu sayaçlar, süreç zaman çizelgesi

---

## ER Diyagramı

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : "sahibidir"
    AppUser ||--o| Veteriner : "hesabıdır"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalıştırır"
    Veteriner ||--o{ Musaitlik : "çalışma saatleri"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "için"
    Veteriner ||--o{ Randevu : "yürütür"
    Hizmet ||--o{ Randevu : "kapsamında"

    AppUser {
        string Id PK
        string Ad
        string Soyad
        string Email
        string PhoneNumber
        string McpTokenHash
    }
    Klinik {
        int KlinikId PK
        string Ad
        string Adres
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int HizmetId PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int VeterinerId PK
        int KlinikId FK
        string AppUserId FK
        string Ad
        string Soyad
    }
    Musaitlik {
        int MusaitlikId PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    UzmanlikAlani {
        int UzmanlikAlaniId PK
        string Ad
    }
    EvcilHayvan {
        int EvcilHayvanId PK
        string AppUserId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografUrl
    }
    AsiKaydi {
        int AsiKaydiId PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
    Randevu {
        int RandevuId PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        datetime BitisZamani
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

> Diyagram GitHub üzerinde otomatik çizilir (Mermaid).

---

## Kurulum

**Gereksinimler:** .NET 10 SDK, SQL Server (LocalDB veya Express), Visual Studio 2022+

```bash
git clone https://github.com/yelda-batti0/VeterinerKlinigi.git
cd VeterinerKlinigi
```

1. **Bağlantı dizesi.** Depoda parola içeren bir bağlantı dizesi bulunmaz. Windows kimlik doğrulaması kullanılıyorsa `appsettings.json` içindeki varsayılan değer yeterlidir:
   ```
   Server=localhost;Database=VeterinerKlinigiDb;Trusted_Connection=True;TrustServerCertificate=True
   ```
   SQL kullanıcı adı / parola gerekiyorsa değeri **User Secrets** ile verin (depoya girmez):
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;User Id=...;Password=...;TrustServerCertificate=True"
   ```
2. **Veritabanı.** Package Manager Console'da:
   ```
   Update-Database
   ```
3. **Çalıştırma.** `F5`. İlk açılışta roller ve admin hesabı otomatik oluşturulur.
   - Site: `https://localhost:7072`
   - Swagger: `https://localhost:7072/swagger`
   - MCP: `https://localhost:7072/mcp`

---

## Test Hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `OGRENCI_NUMARASI@sakarya.edu.tr` | `sau` |
| Veteriner | `hekim{VeterinerId}@vetklinik.com` (örn. `hekim14@vetklinik.com`) | `Demo123!` |
| Üye | `...@ornek.vetklinik.com` (örnek veriler) | `Demo123!` |

> Örnek veri hesaplarının şifreleri, geliştirme ortamında uygulama açılırken `DemoHesapSeeder` tarafından Identity üzerinden (hash'lenerek) atanır. Şifreler veritabanında düz metin olarak tutulmaz.

---

## REST API

Swagger arayüzü: **`/swagger`**. Tüm cevaplar DTO'dur; filtreler LINQ ile uygulanır. Korumalı uçlar giriş çerezi ister; girişsiz istek **401**, yetkisiz rol **403** döner.

### Uçlar

| Metot | Uç | Yetki | Açıklama | Kodlar |
|---|---|---|---|---|
| GET | `/api/klinikler?arama=` | Herkes | Klinik listesi | 200 |
| GET | `/api/klinikler/{id}` | Herkes | Tek klinik | 200, 404 |
| GET | `/api/hizmetler?klinikId=&arama=` | Herkes | Hizmet listesi | 200, 400, 404 |
| GET | `/api/hizmetler/{id}` | Herkes | Tek hizmet | 200, 404 |
| GET | `/api/veterinerler?klinikId=&hizmetId=&uzmanlikId=&arama=` | Herkes | Hekim listesi (çoklu filtre) | 200, 400, 404 |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim | 200, 404 |
| GET | `/api/randevular/uygun-saatler?veterinerId=&hizmetId=&tarih=` | Herkes | Boş saatler | 200, 400, 404 |
| GET | `/api/randevular?durum=&baslangic=&bitis=&arama=&siralama=&sayfa=&sayfaBoyutu=` | Giriş | Rol bazlı liste (üye: kendi, hekim: kendi, admin: tümü) | 200, 400, 401 |
| GET | `/api/randevular/{id}` | Giriş | Tek randevu (yetkisizse 404) | 200, 404 |
| POST | `/api/randevular` | Üye | Randevu oluştur | **201**, 400 |
| PUT | `/api/randevular/{id}` | Üye | Randevu güncelle | 200, 400, 404 |
| POST | `/api/randevular/{id}/iptal` | Üye | İptal | 200, 400, 404 |
| POST | `/api/randevular/{id}/onayla` | Admin, Veteriner | Onayla | 200, 400, 404 |
| POST | `/api/randevular/{id}/reddet` | Admin, Veteriner | Reddet | 200, 400, 404 |

### Örnekler

**Filtreli hekim listesi: 200**
```http
GET /api/veterinerler?klinikId=1&uzmanlikId=3
```

**Bulunamayan kayıt: 404**
```http
GET /api/klinikler/99999
```
```json
{ "mesaj": "99999 numaralı klinik bulunamadı." }
```

**Uygun saatler: 200**
```http
GET /api/randevular/uygun-saatler?veterinerId=1&hizmetId=2&tarih=2026-12-10
```
```json
{
  "veterinerId": 1,
  "hizmetId": 2,
  "tarih": "2026-12-10",
  "adet": 14,
  "saatler": ["09:00", "09:15", "09:30", "10:30", "..."]
}
```

**Randevu oluşturma: 201 Created**
```http
POST /api/randevular
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 2,
  "tarih": "2026-12-10",
  "saat": "10:30:00"
}
```
```http
HTTP/1.1 201 Created
Location: /api/randevular/1250
```
```json
{
  "randevuId": 1250,
  "baslangicZamani": "2026-12-10T10:30:00",
  "bitisZamani": "2026-12-10T11:00:00",
  "durum": "Bekliyor",
  "evcilHayvanAd": "Pamuk",
  "hizmetAd": "Karma Aşı",
  "veterinerAdSoyad": "Nazlı Bulut",
  "klinikAd": "..."
}
```

**Aynı saate tekrar istek (çakışma): 400**
```json
{ "mesaj": "Seçilen saat artık müsait değil." }
```

---

## MCP Sunucusu

Uygulama, [Model Context Protocol](https://modelcontextprotocol.io) uyumlu bir sunucuyu **`/mcp`** adresinde (Streamable HTTP) sunar. Claude, VS Code Copilot veya MCP Inspector gibi istemciler bağlanarak üyenin verileriyle çalışabilir.

### Yetkilendirme
- Üye, **Yapay Zekâ Erişimi** sayfasından kişisel bir erişim anahtarı (`vk_...`) oluşturur.
- Anahtar yalnızca oluşturulduğu anda bir kez gösterilir; veritabanında **SHA-256 hash'i** saklanır. İstendiğinde iptal edilip yenilenebilir.
- İstemci her istekte `Authorization: Bearer vk_...` başlığını gönderir. Anahtarsız veya geçersiz anahtarla gelen istek **401** alır.
- Araçlar **yalnızca anahtar sahibinin** hayvanlarını, aşılarını ve randevularını döndürür. Başka bir kullanıcının hayvanı adına randevu oluşturulamaz.

### Araçlar

| Araç | Tür | Açıklama |
|---|---|---|
| `hayvanlarim` | okuma | Kullanıcının evcil hayvanları |
| `hekim_ara` | okuma | Klinik / hizmet adına göre hekimler ve verdikleri hizmetler |
| `uygun_saatler` | okuma | Hekim + hizmet + gün için boş saatler (`IRandevuService`) |
| `asi_takvimi` | okuma | Aşı geçmişi, yaklaşan ve gecikmiş dozlar |
| `randevularim` | okuma | Yaklaşan veya geçmiş randevular (`IRandevuService`) |
| `randevu_olustur` | **yazma** | Yeni randevu oluşturur; çakışma ve sahiplik kontrolleri servis katmanında (`IRandevuService`) |

### İstemci yapılandırması (VS Code + GitHub Copilot)
Proje kök klasörüne `.mcp.json` dosyası oluşturulur (dosya anahtar içerdiği için `.gitignore` ile dışlanmıştır):
```json
{
  "mcpServers": {
    "veteriner-klinigi": {
      "type": "http",
      "url": "http://localhost:5201/mcp",
      "headers": { "Authorization": "Bearer vk_ANAHTARINIZ" }
    }
  }
}
```
Ardından Copilot Chat **Agent** modunda açılır ve doğal dille soru sorulur (örn. *"Hayvanlarımın aşı durumu nasıl?"*).

### Örnek kullanım

> **Kullanıcı:** Pamuk'un aşıları ne durumda? Gecikmiş varsa önümüzdeki hafta aşı randevusu al.

Asistanın yaptığı çağrılar:

1. `asi_takvimi()` →
   ```json
   [{ "evcilHayvanId": 1, "hayvan": "Pamuk",
      "yaklasanVeGecikmisDozlar": [{ "asi": "Kuduz", "tarih": "2026-11-20", "durum": "GECİKMİŞ (15 gün)" }] }]
   ```
2. `hekim_ara(hizmet: "aşı")` → `veterinerId: 14`, `hizmetId: 2`
3. `uygun_saatler(veterinerId: 14, hizmetId: 2, tarih: "2026-12-08")` → `["09:00", "09:15", "11:30", ...]`
4. `randevu_olustur(evcilHayvanId: 1, veterinerId: 14, hizmetId: 2, tarih: "2026-12-08", saat: "11:30")` →
   ```
   Randevu oluşturuldu ve hekim onayına gönderildi.
   { "randevuId": 1251, "tarih": "2026-12-08 Pazartesi 11:30", "durum": "Onay Bekliyor",
     "hayvan": "Pamuk", "hizmet": "Kuduz Aşısı", "hekim": "Nazlı Bulut" }
   ```

---

## Güvenlik ve Yetkilendirme

- **Rol bazlı erişim**: `[Authorize(Roles = ...)]` ile Admin, Veteriner ve Üye alanları ayrılır.
- **Kayıt sahipliği**: tüm sorgular giriş yapan kullanıcıya göre filtrelenir (`AppUserId` / `VeterinerId`). Adres çubuğunda id değiştirerek başka bir üyenin hayvanı, aşı kaydı veya randevusu görüntülenemez ya da düzenlenemez; bu durumda "bulunamadı" mesajı (API'de **404**) döner.
- **Hekim izolasyonu**: hekim yalnızca kendi randevularında işlem yapabilir; filtre parametresi adres çubuğundan değiştirilse bile kendi kaydına sabitlenir.
- **Şifreler** Identity tarafından hash'lenerek saklanır. **MCP anahtarları** SHA-256 hash olarak saklanır.
- Tüm POST formlarında **AntiForgery** doğrulaması vardır.
- Depoda parola içeren bağlantı dizesi veya API anahtarı **bulunmaz**. Yüklenen fotoğraflar (`wwwroot/uploads/`) ve `.vscode/mcp.json` `.gitignore` ile dışlanmıştır.

---

## Ekran Görüntüleri

> Görseller `docs/ekranlar/` klasöründedir.

### Ana Sayfa
| | |
|---|---|
| ![](docs/ekranlar/anasayfa-1.png) | ![](docs/ekranlar/anasayfa-2.png) |
| ![](docs/ekranlar/anasayfa-3.png) | ![](docs/ekranlar/anasayfa-4.png) |
| ![](docs/ekranlar/anasayfa-5.png) | ![](docs/ekranlar/anasayfa-6.png) |
| ![](docs/ekranlar/anasayfa-7.png) | ![](docs/ekranlar/anasayfa-8.png) |

### Giriş
| **Giriş Yap** | **Veteriner Girişi** |
|---|---|
| ![](docs/ekranlar/girisyap.png) | ![](docs/ekranlar/veterinergiris.png) |

### Üye Paneli
| | |
|---|---|
| ![](docs/ekranlar/uyepaneli-1.png) | ![](docs/ekranlar/uyepaneli-2.png) |

### Admin Paneli
| **Dashboard** | |
|---|---|
| ![](docs/ekranlar/dashboard-1.png) | ![](docs/ekranlar/dashboard-2.png) |
| ![](docs/ekranlar/dashboard-3.png) | |

| **Klinikler** | **Hizmetler** |
|---|---|
| ![](docs/ekranlar/adminpaneli-klinikler.png) | ![](docs/ekranlar/adminpaneli-hizmetler.png) |

| **Veterinerler** | **Uzmanlık Alanları** |
|---|---|
| ![](docs/ekranlar/adminpaneli-veterinerler.png) | ![](docs/ekranlar/adminpaneli-uzmanlik.png) |

| **Randevu Yönetimi** |
|---|
| ![](docs/ekranlar/adminpaneli-randevular.png) |

### MCP — Yapay Zekâ Asistanı (VS Code Copilot)
| **Aşı sorgusu** | **Randevu oluşturma (veri yazma)** |
|---|---|
| ![](docs/ekranlar/13-mcp-vscode-asi.png) | ![](docs/ekranlar/14-mcp-vscode-randevu.png) |

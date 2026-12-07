# Kampüs Etkinlik ve Kulüp Yönetim Sistemi

Üniversite kulüplerinin etkinlik yayınladığı, öğrencilerin de bu etkinliklere kontenjan dahilinde katıldığı küçük ölçekli bir bilgi sistemi. ASP.NET Core MVC ve PostgreSQL ile geliştirilmiştir.

> **BLM5227 – Web Programlama Projesi**
> Hasan Furkan Kesgin – 26574564

---

## İçindekiler

1. [Kısaca ne yapıyor?](#kısaca-ne-yapıyor)
2. [Kullanılan teknolojiler](#kullanılan-teknolojiler)
3. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
4. [Roller ve yetkiler](#roller-ve-yetkiler)
5. [Özellikler ve işleyiş](#özellikler-ve-işleyiş)
6. [JavaScript: DOM, jQuery ve AJAX](#javascript-dom-jquery-ve-ajax)
7. [Veritabanı (DB-first)](#veritabanı-db-first)
8. [Güvenlik](#güvenlik)
9. [Proje yapısı](#proje-yapısı)
10. [Sorun giderme](#sorun-giderme)

---

## Kısaca ne yapıyor?

- **Admin** kulüpleri oluşturur ve kullanıcılara rol verir (bir kullanıcıyı bir kulübün yetkilisi yapar).
- **Üretici** (kulüp yetkilisi) yalnızca kendi kulübünün etkinliklerini oluşturur, düzenler, siler ve katılımcı listesini görür.
- **Tüketici** (öğrenci) yaklaşan etkinlikleri listeler, arar, filtreler ve sayfa yenilenmeden etkinliğe katılır veya katılımını iptal eder.

Yeni kayıt olan her kullanıcı **Tüketici** olarak başlar.

## Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama çatısı | ASP.NET Core MVC (.NET 10) |
| Veritabanı | PostgreSQL 17 (Docker ile) |
| Veri erişimi | Entity Framework Core 10 + Npgsql (**DB-first**: modeller veritabanından üretildi) |
| Arayüz | Razor görünümleri, Bootstrap 5 |
| İstemci tarafı | JavaScript (DOM), jQuery, jQuery AJAX, jQuery Validation |
| Kimlik doğrulama | Cookie tabanlı kimlik doğrulama, rol tabanlı yetkilendirme, ASP.NET Core `PasswordHasher` |

## Kurulum ve çalıştırma

### Gerekenler

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (PostgreSQL'i çalıştırmak için)

### 1. Projeyi indir

```bash
git clone https://github.com/kesginfurkan/web-programming-kampus-etkinlik-project.git
cd web-programming-kampus-etkinlik-project
```

### 2. Veritabanını başlat

```bash
docker compose up -d
```

Bu komut `localhost:5432` üzerinde bir PostgreSQL sunucusu başlatır. Veritabanı ilk kez oluşturulurken `database/schema.sql` **otomatik olarak çalıştırılır**; tablolar ve roller elle oluşturulmaz.

Uygulamanın bağlantı ayarı `src/KampusEtkinlik/appsettings.Development.json` dosyasında hazırdır ve bu Docker veritabanına bağlanır. Ek bir ayar yapmana gerek yoktur.

> Buradaki parola (`kampus_dev_password`) yalnızca yerel geliştirme içindir.

### 3. HTTPS geliştirme sertifikasına güven (bir kerelik)

```bash
dotnet dev-certs https --trust
```

### 4. Uygulamayı çalıştır

```bash
cd src/KampusEtkinlik
dotnet run
```

Tarayıcıda **https://localhost:7180** adresini aç. (`http://localhost:5180` adresi otomatik olarak HTTPS'e yönlendirilir.)

### 5. İlk Admin hesabını oluştur

Uygulamada kayıt olan herkes Tüketici olur; ilk Admin'i veritabanından atamak gerekir:

1. Uygulamada **Hesap oluştur** sayfasından kayıt ol.
2. Proje kök klasöründe şu komutu çalıştır (e-postayı kendi adresinle değiştir):

   ```bash
   docker compose exec db psql -U kampus -d kampus_etkinlik \
     -c "UPDATE users SET role_code = 'Admin' WHERE normalized_email = upper('ornek@eposta.com');"
   ```

3. Tarayıcıda sayfayı yenile. Yeniden giriş yapmana gerek yok; rol değişikliği bir sonraki istekte algılanır ve Admin menüleri görünür.

Bundan sonra diğer kullanıcıların rolleri uygulama içinden (**Kullanıcı rolleri** sayfası) verilebilir.

## Roller ve yetkiler

| Sayfa / işlem | Ziyaretçi | Tüketici | Üretici | Admin |
|---|:---:|:---:|:---:|:---:|
| Ana sayfa, giriş, kayıt | ✅ | ✅ | ✅ | ✅ |
| Etkinlikleri listeleme, arama, katılma (`/Events`) | | ✅ | | |
| Etkinlik yönetimi (`/ManageEvents`) | | | ✅ yalnızca kendi kulübü | ✅ tüm kulüpler |
| Kulüp yönetimi (`/Clubs`) | | | | ✅ |
| Kullanıcı rolleri (`/Roles`) | | | | ✅ |

- Giriş yapmadan korumalı bir sayfaya gidilirse **giriş sayfasına** yönlendirilir; girişten sonra istenen sayfaya geri dönülür.
- Yetkisi olmayan bir sayfaya gidilirse **"Erişim engellendi"** sayfası gösterilir.
- Üretici, başka bir kulübün etkinliğinin adresini elle yazsa bile o etkinliği göremez, düzenleyemez, silemez (**404**).
- Bir kullanıcının rolü değiştirildiğinde, oturumu kapatması gerekmeden bir sonraki istekte yeni yetkileri geçerli olur.

## Özellikler ve işleyiş

### Hesap işlemleri
- **Kayıt:** ad soyad, e-posta, parola (12–24 karakter) ve parola tekrarı. Aynı e-posta (büyük/küçük harf farkı gözetmeden) ikinci kez kaydedilemez.
- **Giriş / Çıkış:** e-posta ve parola ile giriş; oturum 8 saat geçerlidir.

### Admin
- **Kulüp yönetimi (CRUD):** kulüp oluşturma, listeleme, düzenleme, silme. Aynı adda iki kulüp olamaz. Etkinliği veya yetkilisi bulunan kulüp silinemez; kullanıcıya uyarı gösterilir.
- **Kullanıcı rolleri:** kullanıcıları Tüketici, Üretici veya Admin yapma. Üretici rolü verilirken kulüp seçmek zorunludur. Admin kendi Admin rolünü kaldıramaz.
- **Etkinlik yönetimi:** tüm kulüpler adına etkinlik oluşturabilir ve yönetebilir.

### Üretici (kulüp yetkilisi)
- **Etkinlik yönetimi (CRUD):** başlık, açıklama, konum, başlangıç ve bitiş zamanı (Türkiye saati), kontenjan.
- Etkinlik her zaman Üreticinin kendi kulübüne bağlanır.
- Bitiş zamanı başlangıçtan sonra olmalı, kontenjan en az 1 olmalıdır.
- Kontenjan, o anki katılımcı sayısının altına düşürülemez.
- Etkinlik detayında **katılımcı listesi** ve doluluk (`katılımcı / kontenjan`) görünür.
- Etkinlik silindiğinde ona ait katılım kayıtları da silinir.

### Tüketici (öğrenci)
- **Etkinlik listesi:** henüz bitmemiş etkinlikler kartlar halinde listelenir; her kartta kulüp, konum, tarih ve kalan kontenjan yazar. Katıldığın etkinliklerde "Katılım kaydın var" yazar.
- **Arama ve filtre:** etkinlik adı, kulüp veya konuma göre anlık arama ve kulübe göre filtreleme (sayfa yenilenmez).
- **Katılma / iptal:** etkinlik detayında tek tuşla katıl veya iptal et; kalan kontenjan sayfa yenilenmeden güncellenir.
- Kontenjan dolduğunda buton "Kontenjan dolu" olur; etkinlik başladıktan sonra katılım değiştirilemez ("Katılım kapalı").
- Aynı anda son kontenjan için başvuran iki kişiden yalnızca biri kayıt olabilir (satır kilidi ile).

## JavaScript: DOM, jQuery ve AJAX

| Senaryo | Dosya | Açıklama |
|---|---|---|
| **DOM** | `wwwroot/js/events.js` | Etkinlik listesinde arama kutusu ve kulüp seçimi ile kartlar `hidden` özelliğiyle anlık gizlenir/gösterilir; görünen etkinlik sayısı güncellenir. Türkçe karakterler (`İ/ı`) doğru karşılaştırılır. |
| **jQuery** | `wwwroot/js/events.js`, `wwwroot/js/validation.js` | Olay bağlama, buton ve metin güncellemeleri; rol formunda kulüp alanının yalnızca "Üretici" seçilince gösterilmesi. |
| **AJAX** | `wwwroot/js/events.js` | "Etkinliğe katıl / Katılımı iptal et" butonu formu `$.ajax` ile gönderir. Sunucu JSON döner (`remaining`, `joined`, `closed`, `message`); sayfa yenilenmeden kalan kontenjan, buton metni ve bilgi mesajı güncellenir. Kontenjan dolu veya etkinlik başlamışsa sunucu `409` döner ve arayüz buna göre güncellenir. |
| **İstemci tarafı doğrulama** | `wwwroot/js/validation.js` | Tüm formlar (kayıt, giriş, kulüp, etkinlik, rol) gönderilmeden önce jQuery Validation ile denetlenir; hata mesajları Türkçedir. Sunucudaki kurallara ek olarak iki özel kural yazılmıştır: **bitiş > başlangıç** (`after`) ve **Üretici seçilirse kulüp zorunlu** (`requiredif`). Aynı kurallar sunucuda da tekrar denetlenir. |

## Veritabanı (DB-first)

Proje **Code First değildir**. Önce veritabanı tasarlandı (`database/schema.sql`), ardından modeller bu veritabanından Entity Framework Core ile **otomatik üretildi**. Projede EF migration bulunmaz.

### Tablolar

| Tablo | Açıklama |
|---|---|
| `roles` | Rol kodları: `Admin`, `Producer` (Üretici), `Consumer` (Tüketici) |
| `clubs` | Kulüpler (ad benzersiz) |
| `users` | Kullanıcılar; parola hash'i, rol ve (yalnızca Üretici için) bağlı olduğu kulüp |
| `events` | Etkinlikler; kulübe bağlı, başlangıç/bitiş UTC olarak tutulur |
| `registrations` | Kullanıcı–etkinlik katılım kayıtları (çoka çok ilişki tablosu) |

### İlişki diyagramı

```mermaid
erDiagram
    roles ||--o{ users : "role_code"
    clubs ||--o{ users : "club_id (yalnızca Üretici)"
    clubs ||--o{ events : "club_id"
    events ||--o{ registrations : "event_id (silinince kayıtlar da silinir)"
    users ||--o{ registrations : "user_id"

    roles {
        varchar code PK
    }
    clubs {
        int id PK
        varchar name UK
        varchar description
    }
    users {
        int id PK
        varchar display_name
        varchar email
        varchar normalized_email UK
        varchar password_hash
        varchar role_code FK
        int club_id FK "NULL olabilir"
    }
    events {
        int id PK
        int club_id FK
        varchar title
        varchar description
        varchar location
        timestamptz starts_at_utc
        timestamptz ends_at_utc
        int capacity
    }
    registrations {
        int event_id PK, FK
        int user_id PK, FK
        timestamptz registered_at_utc
    }
```

### Veritabanı kuralları (CHECK / UNIQUE)

- Üretici rolündeki kullanıcının bir kulübü **olmak zorunda**, diğer rollerin kulübü **olamaz** (`ck_users_role_club`).
- Etkinlik bitişi başlangıçtan sonra olmalı (`ck_events_dates`), kontenjan 0'dan büyük olmalı (`ck_events_capacity`).
- E-posta (`uq_users_normalized_email`) ve kulüp adı (`uq_clubs_name`) benzersizdir.
- Bir kullanıcı aynı etkinliğe yalnızca bir kez kayıt olabilir (`pk_registrations`).

### Modellerin veritabanından üretilmesi

`Models/` altındaki varlık sınıfları ve `Data/CampusDbContext.cs`, çalışan veritabanından şu komutla üretilmiştir:

```bash
cd src/KampusEtkinlik
dotnet tool restore
dotnet ef dbcontext scaffold "Name=ConnectionStrings:Campus" Npgsql.EntityFrameworkCore.PostgreSQL \
  --context CampusDbContext --context-dir Data --output-dir Models --no-onconfiguring --force
```

Komut tekrar çalıştırıldığında depodaki dosyaların birebir aynısını üretir.

## Güvenlik

- **Parolalar** düz metin olarak saklanmaz; ASP.NET Core `PasswordHasher` (PBKDF2) ile hash'lenir.
- **Kimlik doğrulama çerezi** yalnızca HTTPS üzerinden gönderilir (`Secure`) ve 8 saat geçerlidir. Her istekte kullanıcının veritabanındaki güncel rolü kontrol edilir; silinen kullanıcının oturumu kapanır.
- **Yetkilendirme** controller seviyesinde `[Authorize(Roles = ...)]` ile yapılır; Üretici için ayrıca sorgu seviyesinde kulüp filtresi uygulanır.
- **CSRF:** tüm POST istekleri (AJAX dahil) anti-forgery token ile korunur.
- **Doğrulama** hem istemci tarafında (jQuery Validation) hem sunucu tarafında yapılır; istemci tarafı atlanırsa sunucu yine reddeder.
- **Eşzamanlılık:** katılım ve kontenjan güncellemeleri etkinlik satırını `SELECT ... FOR UPDATE` ile kilitleyen bir transaction içinde yapılır; kontenjan aşılamaz.

## Proje yapısı

```
├── docker-compose.yml          PostgreSQL (yerel geliştirme)
├── database/
│   └── schema.sql              Veritabanı tasarımı (tablolar, ilişkiler, kurallar)
└── src/KampusEtkinlik/
    ├── Program.cs              Uygulama, kimlik doğrulama ve servis ayarları
    ├── Controllers/            Account, Events, ManageEvents, Clubs, Roles, Home
    ├── Models/                 Veritabanından üretilen varlık sınıfları
    ├── Data/                   CampusDbContext (veritabanından üretildi)
    ├── ViewModels/             Form ve görünüm modelleri (doğrulama kuralları)
    ├── Security/               Çerez doğrulama (rol değişikliğini algılama)
    ├── Views/                  Razor görünümleri (Bootstrap)
    └── wwwroot/js/
        ├── events.js           DOM arama/filtre + AJAX katılım
        └── validation.js       jQuery Validation özel kuralları
```

## Sorun giderme

| Sorun | Çözüm |
|---|---|
| `docker compose up` "port 5432 is already allocated" hatası veriyor | Bilgisayarda başka bir PostgreSQL çalışıyor. `docker-compose.yml` içinde `127.0.0.1:5432:5432` satırını örneğin `127.0.0.1:5434:5432` yap ve `appsettings.Development.json` içindeki `Port=5432` değerini de `5434` olarak değiştir. |
| Tarayıcı "bağlantınız gizli değil" uyarısı veriyor | `dotnet dev-certs https --trust` komutunu çalıştır ve tarayıcıyı yeniden başlat. |
| Veritabanını sıfırdan kurmak istiyorum | `docker compose down -v` ve ardından `docker compose up -d`. (Tüm veriler silinir; şema yeniden oluşturulur.) |
| Uygulama "Campus veritabanı bağlantısı ayarlanmadı" hatası veriyor | Uygulamayı `src/KampusEtkinlik` klasöründen `dotnet run` ile başlattığından emin ol (Development ayarları bu şekilde yüklenir). |

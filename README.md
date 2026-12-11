# YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması

Windows Forms ile geliştirilmiş, bir çeviri web servisine (API) bağlanarak kullanıcının yazdığı metni seçilen dile çeviren bir uygulama. İstekler `HttpClient` ile **asenkron** gönderilir (istek sürerken arayüz donmaz), servisten dönen **JSON** cevabı `System.Text.Json` ile çözümlenir. Çeviriler bir geçmiş listesinde tutulur, dosyaya kaydedilebilir ve sesli okutulabilir.

Bu proje **Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler

- **Dil:** C#
- **Platform:** .NET 10 (Windows Forms)
- **Geliştirme ortamı:** Visual Studio Community 2026
- **Web isteği:** `HttpClient` + `async/await`
- **JSON çözümleme:** `System.Text.Json` (`JsonDocument`, `JsonSerializer`)
- **NuGet paketleri:** `System.Speech` (çeviriyi sesli okuma)

### Kullanılan çeviri servisi

**Google Translate'in anahtarsız uç noktası** (`https://translate.googleapis.com/translate_a/single?client=gtx`) kullanılmıştır.

- Ücretsizdir ve **API anahtarı gerektirmez**; bu nedenle depoda gizli tutulması gereken bir anahtar yoktur.
- Bu uç nokta Google'ın resmi olarak belgelenmiş bir API'si değildir; ileride değişebilir veya yoğun kullanımda geçici olarak istekleri sınırlayabilir. Gerçek bir üründe resmi, anahtarlı **Google Cloud Translation API** tercih edilmelidir (anahtar kaynak koda yazılmadan, yerel ayar dosyasında tutularak).

**Neden MyMemory kullanılmadı?** Geliştirmenin başında föyde örnek verilen ücretsiz **MyMemory** API'si denendi. MyMemory, sonuçları kullanıcıların eklediği çeviri hafızasından döndürdüğü için kısa ifadelerde hatalı sonuçlar verdi. Örneğin `merhaba` (Türkçe → İngilizce) isteğinin cevabı:

```json
{"responseData":{"translatedText":"Ciao Mondo!","match":1}, ...,
 "matches":[{"segment":"merhaba","translation":"Ciao Mondo!", ...},
            {"segment":"merhaba","translation":"Original classroom adaptation based on a newspaper report; not a verbatim extract.", ...},
            {"segment":"Merhaba ","translation":"Hello ", ...}]}
```

Cevapta makine çevirisi seçeneği de bulunmadığından bu sorun kodla düzeltilemedi ve servis değiştirildi. Çeviri işi tek bir sınıfta (`CeviriServisi`) toplandığı için servis değişikliğinde arayüz kodu değişmedi.

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows, Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü ile) ya da .NET 10 SDK ve **internet bağlantısı**.

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/cansudesayin/YMH219-Translator.git
   ```
2. `YMH219-Translator.slnx` dosyasını Visual Studio ile açın (NuGet paketi otomatik geri yüklenir) ve **F5** ile çalıştırın.

Komut satırından:

```bash
cd YMH219-Translator
dotnet run --project Translator
```

**Kullanım:** Kaynak ve hedef dili seçin, metni yazın ve **Çevir**'e basın (veya **Ctrl+Enter**). **⇄** ile diller ve metinler yer değiştirir.

## Temel Özellikler

- **Hazır dil listesi:** Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Rusça, Arapça, Japonca, Çince (açılır menüden seçim).
- **Asenkron çeviri:** İstek sürerken arayüz donmaz; buton "Çevriliyor..." olur, durum çubuğunda ilerleme göstergesi döner, dil seçimi geçici olarak kilitlenir.
- **Dil takası (⇄), Temizle, Çeviriyi Kopyala** (panoya).
- **Karakter sayacı:** En fazla 500 karakter; sınıra ulaşınca sayaç kırmızı olur.
- **Çeviri geçmişi:** Her çeviri zaman ve dillerle birlikte listeye eklenir (en yenisi üstte). Geçmiş `%APPDATA%\YMH219-Translator\gecmis.json` dosyasında saklandığı için uygulama kapatılıp açılınca kaybolmaz. Bir kayda çift tıklanınca çeviri yeniden açılır.
- **Geçmişi dosyaya kaydetme:** Geçmiş okunabilir bir **TXT** dosyasına aktarılabilir; **Geçmişi Temizle** ile silinebilir (onay sorulur).
- **Sesli okuma:** Çeviri, hedef dile uygun bilgisayarda kurulu Windows sesiyle okunur (ör. Türkçe için *Microsoft Tolga*); okuma sırasında buton **Durdur**'a dönüşür.
- **Hata yönetimi:** Uygulama hiçbir durumda kapanmaz, kullanıcıya anlaşılır mesaj gösterir:
  - boş metin, aynı kaynak/hedef dil, 500 karakteri aşan metin (istek gönderilmeden),
  - internet bağlantısı yok / servise ulaşılamıyor, zaman aşımı (10 sn), çok fazla istek (HTTP 429), diğer HTTP hataları,
  - servisten beklenmeyen veya boş cevap,
  - hedef dil için kurulu ses bulunmaması, geçmiş dosyasının okunamaması/yazılamaması, panonun kullanılamaması.

## Sınıf Tasarımı

| Sınıf | Görevi |
|---|---|
| `Dil` (record) | Dil kodu ve adı; `Liste` ile hazır dil listesi |
| `CeviriServisi` | Çeviri işlemini kapsüller: girdi kontrolü, `HttpClient` ile asenkron istek, JSON cevabını çözümleme, ağ/servis hatalarını `CeviriHatasi`'na çevirme (`IDisposable`) |
| `CeviriSonucu` (record) | Kaynak metin, çeviri, diller, kullanılan servis ve zaman |
| `CeviriHatasi` | Kullanıcıya gösterilebilecek çeviri hataları için özel istisna sınıfı |
| `GecmisDeposu` | Çeviri geçmişini tutar; JSON olarak yükler/kaydeder, TXT'ye aktarır |
| `GecmisKaydi` (record) | Geçmişteki tek bir çeviri kaydı |
| `SesliOkuyucu` | `SpeechSynthesizer` sarmalayıcısı: dile uygun sesi bulur, okur/durdurur, okuma bitince olay bildirir (`IDisposable`) |
| `Form1` | Arayüz: dil seçimi, metin kutuları, butonlar, geçmiş listesi ve durum çubuğu |

## Ekran Görüntüleri

**Ana pencere: aynı cümlenin dört farklı dile çevirisi ve çeviri geçmişi**

![Çeviri ve geçmiş](ekran-goruntuleri/ekran1.png)

**İnternet bağlantısı yokken: anlaşılır hata mesajı, uygulama kapanmıyor**

![Çevrimdışı hata mesajı](ekran-goruntuleri/ekran2.png)

**Türkçe → Japonca çeviri**

![Japonca çeviri](ekran-goruntuleri/ekran3.png)

## Bilinen Sınırlamalar ve Geliştirme Notları

- Uygulama **internet bağlantısı** gerektirir.
- Kullanılan Google uç noktası resmi değildir; değişebilir veya geçici olarak istek sınırlaması uygulayabilir (bu durumda kullanıcıya mesaj gösterilir).
- Tek seferde en fazla **500 karakter** çevrilir.
- Sesli okuma yalnızca bilgisayarda o dil için **kurulu bir Windows sesi** varsa çalışır (geliştirme yapılan bilgisayarda yalnızca Türkçe ses bulunuyordu). Yeni sesler *Ayarlar → Zaman ve dil → Konuşma* bölümünden eklenebilir. `System.Speech` yalnızca Windows'ta çalışır.
- Kaynak dil otomatik algılanmaz; kullanıcı seçer.
- İleride eklenebilecekler: kaynak dili otomatik algılama, resmi ve anahtarlı bir API'ye geçiş (anahtar yerel ayar dosyasında), geçmişte arama, kelime için sözlük anlamları ve örnek cümleler.

## Öğrenci Bilgileri

- **Ad Soyad:** Cansude Sayın
- **Öğrenci No:** 250541096
- **Ders:** Nesne Tabanlı Programlama (YMH 219)

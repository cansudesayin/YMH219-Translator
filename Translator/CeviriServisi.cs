using System.Net;
using System.Text.Json;

namespace Translator
{
    // Bir çevirinin sonucu: kaynak metin, çeviri, diller, eşleşme oranı ve zaman
    public record CeviriSonucu(string KaynakMetin, string Ceviri, Dil KaynakDil, Dil HedefDil, double EslesmeOrani, DateTime Zaman);

    // Çeviri sırasında oluşan, kullanıcıya gösterilebilecek hatalar
    public class CeviriHatasi : Exception
    {
        public CeviriHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata) { }
    }

    // MyMemory çeviri API'sine istek gönderen ve JSON cevabını çözümleyen servis sınıfı.
    // MyMemory ücretsizdir ve API anahtarı gerektirmez.
    public class CeviriServisi : IDisposable
    {
        public const int MaksimumUzunluk = 500;   // MyMemory'nin tek istekte kabul ettiği üst sınır
        private const string ApiAdresi = "https://api.mymemory.translated.net/get";

        private readonly HttpClient istemci;

        public CeviriServisi()
        {
            istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            istemci.DefaultRequestHeaders.UserAgent.ParseAdd("YMH219-Translator/1.0");
        }

        public async Task<CeviriSonucu> CevirAsync(string metin, Dil kaynak, Dil hedef)
        {
            metin = metin.Trim();
            if (metin == "")
                throw new ArgumentException("Çevrilecek bir metin yazın.");
            if (metin.Length > MaksimumUzunluk)
                throw new ArgumentException($"Metin en fazla {MaksimumUzunluk} karakter olabilir.");
            if (kaynak.Kod == hedef.Kod)
                throw new ArgumentException("Kaynak ve hedef dil aynı olamaz.");

            string adres = $"{ApiAdresi}?q={Uri.EscapeDataString(metin)}&langpair={Uri.EscapeDataString(kaynak.Kod + "|" + hedef.Kod)}";

            string json;
            try
            {
                using HttpResponseMessage cevap = await istemci.GetAsync(adres);
                if (!cevap.IsSuccessStatusCode)
                    throw new CeviriHatasi($"Çeviri servisi hata döndürdü (HTTP {(int)cevap.StatusCode}). Daha sonra tekrar deneyin.");
                json = await cevap.Content.ReadAsStringAsync();
            }
            catch (HttpRequestException ex)
            {
                throw new CeviriHatasi("Çeviri servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new CeviriHatasi("Çeviri servisi zamanında yanıt vermedi (zaman aşımı). Tekrar deneyin.", ex);
            }

            return CevabiCozumle(json, metin, kaynak, hedef);
        }

        // Örnek cevap: {"responseData":{"translatedText":"Hello","match":1},"responseStatus":200,"responseDetails":""}
        private static CeviriSonucu CevabiCozumle(string json, string metin, Dil kaynak, Dil hedef)
        {
            try
            {
                using JsonDocument belge = JsonDocument.Parse(json);
                JsonElement kok = belge.RootElement;

                if (kok.TryGetProperty("quotaFinished", out JsonElement kota) && kota.ValueKind == JsonValueKind.True)
                    throw new CeviriHatasi("Günlük ücretsiz çeviri sınırı doldu. Yarın tekrar deneyin.");

                int durum = SayiOku(kok, "responseStatus");
                if (durum != 200)
                {
                    string ayrinti = kok.TryGetProperty("responseDetails", out JsonElement d) && d.ValueKind == JsonValueKind.String
                                   ? d.GetString() ?? "" : "";
                    throw new CeviriHatasi($"Çeviri yapılamadı (servis kodu {durum}). {ayrinti}".Trim());
                }

                JsonElement veri = kok.GetProperty("responseData");
                string ceviri = veri.GetProperty("translatedText").GetString() ?? "";
                double oran = veri.TryGetProperty("match", out JsonElement m) && m.ValueKind == JsonValueKind.Number
                            ? m.GetDouble() : 0;

                if (ceviri.Trim() == "")
                    throw new CeviriHatasi("Servis boş bir çeviri döndürdü.");
                if (ceviri.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
                    throw new CeviriHatasi("Günlük ücretsiz çeviri sınırı doldu. Yarın tekrar deneyin.");

                // Servis bazı karakterleri HTML kodu olarak döndürebilir (ör. &#39;)
                return new CeviriSonucu(metin, WebUtility.HtmlDecode(ceviri), kaynak, hedef, oran, DateTime.Now);
            }
            catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                throw new CeviriHatasi("Çeviri servisinden beklenmeyen bir cevap geldi.", ex);
            }
        }

        // responseStatus bazen sayı (200), bazen metin ("403") olarak gelir
        private static int SayiOku(JsonElement kok, string alan)
        {
            if (!kok.TryGetProperty(alan, out JsonElement deger)) return 0;
            if (deger.ValueKind == JsonValueKind.Number) return deger.GetInt32();
            if (deger.ValueKind == JsonValueKind.String && int.TryParse(deger.GetString(), out int sayi)) return sayi;
            return 0;
        }

        public void Dispose()
        {
            istemci.Dispose();
        }
    }
}
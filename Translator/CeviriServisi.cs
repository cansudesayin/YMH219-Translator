using System.Net;
using System.Text;
using System.Text.Json;

namespace Translator
{
    // Bir çevirinin sonucu: kaynak metin, çeviri, diller, kullanılan servis ve zaman
    public record CeviriSonucu(string KaynakMetin, string Ceviri, Dil KaynakDil, Dil HedefDil, string Servis, DateTime Zaman);

    // Çeviri sırasında oluşan, kullanıcıya gösterilebilecek hatalar
    public class CeviriHatasi : Exception
    {
        public CeviriHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata) { }
    }

    // Google Translate'in anahtarsız (client=gtx) uç noktasına istek gönderen ve JSON cevabını çözümleyen servis sınıfı.
    // Not: Bu uç nokta ücretsizdir ve API anahtarı gerektirmez, ancak Google'ın resmi olarak belgelenmiş bir API'si değildir.
    public class CeviriServisi : IDisposable
    {
        public const int MaksimumUzunluk = 500;
        public const string ServisAdi = "Google Translate (anahtarsız uç nokta)";
        private const string ApiAdresi = "https://translate.googleapis.com/translate_a/single";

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

            // sl = kaynak dil, tl = hedef dil, dt=t = yalnızca çeviri metni istenir
            string adres = $"{ApiAdresi}?client=gtx&sl={kaynak.Kod}&tl={hedef.Kod}&dt=t&q={Uri.EscapeDataString(metin)}";

            string json;
            try
            {
                using HttpResponseMessage cevap = await istemci.GetAsync(adres);
                if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new CeviriHatasi("Çok fazla istek gönderildi. Biraz bekleyip tekrar deneyin.");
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

            string ceviri = CevabiCozumle(json);
            return new CeviriSonucu(metin, ceviri, kaynak, hedef, ServisAdi, DateTime.Now);
        }

        // Örnek cevap: [[["Hello","merhaba",null,null,10]],null,"tr", ...]
        // İlk eleman, cümle cümle çeviri parçalarının dizisidir; her parçanın ilk elemanı çevrilmiş metindir.
        private static string CevabiCozumle(string json)
        {
            try
            {
                using JsonDocument belge = JsonDocument.Parse(json);
                JsonElement kok = belge.RootElement;

                if (kok.ValueKind != JsonValueKind.Array || kok.GetArrayLength() == 0 || kok[0].ValueKind != JsonValueKind.Array)
                    throw new CeviriHatasi("Çeviri servisinden beklenmeyen bir cevap geldi.");

                StringBuilder ceviri = new StringBuilder();
                foreach (JsonElement parca in kok[0].EnumerateArray())
                {
                    if (parca.ValueKind == JsonValueKind.Array && parca.GetArrayLength() > 0 && parca[0].ValueKind == JsonValueKind.String)
                        ceviri.Append(parca[0].GetString());
                }

                if (ceviri.ToString().Trim() == "")
                    throw new CeviriHatasi("Servis boş bir çeviri döndürdü.");
                return ceviri.ToString();
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException || ex is IndexOutOfRangeException)
            {
                throw new CeviriHatasi("Çeviri servisinden beklenmeyen bir cevap geldi.", ex);
            }
        }

        public void Dispose()
        {
            istemci.Dispose();
        }
    }
}
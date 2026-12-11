using System.Text;
using System.Text.Json;

namespace Translator
{
    // Çeviri geçmişindeki bir kayıt
    public record GecmisKaydi(DateTime Zaman, string KaynakDil, string HedefDil, string KaynakMetin, string Ceviri);

    // Çeviri geçmişini tutar. Uygulama kapanıp açılınca kaybolmaması için
    // kullanıcının AppData klasöründe JSON dosyası olarak saklar.
    public class GecmisDeposu
    {
        private readonly List<GecmisKaydi> kayitlar = new List<GecmisKaydi>();

        public string DosyaYolu { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-Translator", "gecmis.json");

        public IReadOnlyList<GecmisKaydi> Kayitlar => kayitlar;

        public void Yukle()
        {
            kayitlar.Clear();
            if (!File.Exists(DosyaYolu)) return;

            string json = File.ReadAllText(DosyaYolu);
            List<GecmisKaydi>? okunan = JsonSerializer.Deserialize<List<GecmisKaydi>>(json);
            if (okunan != null)
                kayitlar.AddRange(okunan);
        }

        // Yeni çeviri listenin en üstüne eklenir ve dosyaya yazılır
        public void Ekle(CeviriSonucu sonuc)
        {
            kayitlar.Insert(0, new GecmisKaydi(sonuc.Zaman, sonuc.KaynakDil.Ad, sonuc.HedefDil.Ad, sonuc.KaynakMetin, sonuc.Ceviri));
            Kaydet();
        }

        public void Temizle()
        {
            kayitlar.Clear();
            Kaydet();
        }

        private void Kaydet()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DosyaYolu)!);
            string json = JsonSerializer.Serialize(kayitlar, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(DosyaYolu, json, Encoding.UTF8);
        }

        // Geçmişi okunabilir bir metin dosyasına aktarır
        public void MetinOlarakKaydet(string dosya)
        {
            using (StreamWriter yazici = new StreamWriter(dosya, false, Encoding.UTF8))
            {
                yazici.WriteLine($"Çeviri Geçmişi - {DateTime.Now:dd.MM.yyyy HH:mm} ({kayitlar.Count} kayıt)");
                yazici.WriteLine(new string('-', 60));
                foreach (GecmisKaydi k in kayitlar)
                {
                    yazici.WriteLine($"[{k.Zaman:dd.MM.yyyy HH:mm:ss}] {k.KaynakDil} → {k.HedefDil}");
                    yazici.WriteLine($"  Metin : {k.KaynakMetin}");
                    yazici.WriteLine($"  Çeviri: {k.Ceviri}");
                    yazici.WriteLine();
                }
            }
        }
    }
}
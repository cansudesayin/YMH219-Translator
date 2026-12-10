namespace Translator
{
    // Uygulamada seçilebilen bir dil: API'nin beklediği kod ve Türkçe adı
    public record Dil(string Kod, string Ad)
    {
        // ComboBox'ta görünecek metin
        public override string ToString() => $"{Ad} ({Kod})";

        // Hazır dil listesi
        public static readonly Dil[] Liste =
        {
            new Dil("tr", "Türkçe"),
            new Dil("en", "İngilizce"),
            new Dil("de", "Almanca"),
            new Dil("fr", "Fransızca"),
            new Dil("es", "İspanyolca"),
            new Dil("it", "İtalyanca"),
            new Dil("ru", "Rusça"),
            new Dil("ar", "Arapça"),
            new Dil("ja", "Japonca"),
            new Dil("zh-CN", "Çince")
        };
    }
}
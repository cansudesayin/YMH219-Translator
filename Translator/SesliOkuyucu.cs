using System.Speech.Synthesis;

namespace Translator
{
    // Çevrilen metni, hedef dile uygun kurulu Windows sesiyle okur
    public class SesliOkuyucu : IDisposable
    {
        private readonly SpeechSynthesizer sentezleyici = new SpeechSynthesizer();

        public bool Okuyor { get; private set; }

        public event Action? OkumaBitti;

        public SesliOkuyucu()
        {
            sentezleyici.SetOutputToDefaultAudioDevice();
            sentezleyici.SpeakCompleted += (s, e) =>
            {
                Okuyor = false;
                OkumaBitti?.Invoke();
            };
        }

        // Dil koduna (ör. "tr", "en", "zh-CN") uygun, bilgisayarda kurulu ilk sesi bulur
        private InstalledVoice? SesBul(string dilKodu)
        {
            string ikiHarf = dilKodu.Split('-')[0].ToLowerInvariant();
            return sentezleyici.GetInstalledVoices()
                               .FirstOrDefault(v => v.Enabled && v.VoiceInfo.Culture.TwoLetterISOLanguageName == ikiHarf);
        }

        public void Oku(string metin, string dilKodu)
        {
            InstalledVoice ses = SesBul(dilKodu)
                ?? throw new InvalidOperationException("Bu dil için bilgisayarda kurulu bir konuşma sesi yok.");

            sentezleyici.SpeakAsyncCancelAll();
            sentezleyici.SelectVoice(ses.VoiceInfo.Name);
            Okuyor = true;
            sentezleyici.SpeakAsync(metin);
        }

        public void Durdur()
        {
            sentezleyici.SpeakAsyncCancelAll();
            Okuyor = false;
        }

        public void Dispose()
        {
            sentezleyici.SpeakAsyncCancelAll();
            sentezleyici.Dispose();
        }
    }
}
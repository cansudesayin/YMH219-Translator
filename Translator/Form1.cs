using System.Runtime.InteropServices;
using System.Text.Json;

namespace Translator
{
    public partial class Form1 : Form
    {
        private readonly CeviriServisi servis = new CeviriServisi();
        private readonly GecmisDeposu gecmis = new GecmisDeposu();
        private readonly SesliOkuyucu okuyucu = new SesliOkuyucu();

        // Dil seçimi ve metinler
        private readonly ComboBox cmbKaynak = new ComboBox();
        private readonly ComboBox cmbHedef = new ComboBox();
        private readonly Button btnTakas = new Button();
        private readonly TextBox txtKaynak = new TextBox();
        private readonly TextBox txtHedef = new TextBox();
        private readonly Label lblKarakter = new Label();
        private readonly Label lblServis = new Label();

        // Butonlar
        private readonly Button btnCevir = new Button();
        private readonly Button btnTemizle = new Button();
        private readonly Button btnKopyala = new Button();
        private readonly Button btnSesliOku = new Button();
        private readonly ToolTip ipucu = new ToolTip();

        // Çeviri geçmişi
        private readonly ListView lstGecmis = new ListView();
        private readonly Button btnGecmisKaydet = new Button();
        private readonly Button btnGecmisTemizle = new Button();
        private readonly Label lblGecmisBilgi = new Label();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblDurum = new ToolStripStatusLabel();
        private readonly ToolStripProgressBar prgIstek = new ToolStripProgressBar();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            okuyucu.OkumaBitti += () => ArayuzdeCalistir(SesDugmesiniGuncelle);

            FormClosing += (s, e) =>
            {
                okuyucu.Dispose();
                servis.Dispose();
            };
            Shown += (s, e) => GecmisiYukle();

            KarakterSayisiniGuncelle();
            SesDugmesiniGuncelle();
        }

        // ---------- Arayüz ----------

        private void ArayuzuOlustur()
        {
            Text = "Çok Dilli Sözlük ve Çeviri - YMH219";
            ClientSize = new Size(1000, 760);
            MinimumSize = new Size(800, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F);

            // Dil seçimi (hazır dil listesi)
            cmbKaynak.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbKaynak.Width = 200;
            cmbKaynak.Items.AddRange(Dil.Liste);
            cmbKaynak.SelectedIndex = 0;   // Türkçe

            cmbHedef.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbHedef.Width = 200;
            cmbHedef.Items.AddRange(Dil.Liste);
            cmbHedef.SelectedIndex = 1;    // İngilizce

            btnTakas.Text = "⇄";
            btnTakas.Size = new Size(48, 32);
            btnTakas.Click += BtnTakas_Click;
            ipucu.SetToolTip(btnTakas, "Dilleri ve metinleri yer değiştir");

            FlowLayoutPanel dilSatiri = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(2) };
            dilSatiri.Controls.AddRange(new Control[] { Etiket("Kaynak dil:"), cmbKaynak, btnTakas, Etiket("Hedef dil:"), cmbHedef });

            // Metin kutuları
            txtKaynak.Multiline = true;
            txtKaynak.Dock = DockStyle.Fill;
            txtKaynak.ScrollBars = ScrollBars.Vertical;
            txtKaynak.Font = new Font("Segoe UI", 12F);
            txtKaynak.MaxLength = CeviriServisi.MaksimumUzunluk;
            txtKaynak.TextChanged += (s, e) => KarakterSayisiniGuncelle();
            txtKaynak.KeyDown += TxtKaynak_KeyDown;

            txtHedef.Multiline = true;
            txtHedef.Dock = DockStyle.Fill;
            txtHedef.ScrollBars = ScrollBars.Vertical;
            txtHedef.Font = new Font("Segoe UI", 12F);
            txtHedef.ReadOnly = true;
            txtHedef.BackColor = Color.White;
            txtHedef.TextChanged += (s, e) => SesDugmesiniGuncelle();

            lblKarakter.Dock = DockStyle.Bottom;
            lblKarakter.Height = 24;
            lblKarakter.TextAlign = ContentAlignment.MiddleRight;
            lblKarakter.ForeColor = Color.DimGray;

            lblServis.Dock = DockStyle.Bottom;
            lblServis.Height = 24;
            lblServis.TextAlign = ContentAlignment.MiddleRight;
            lblServis.ForeColor = Color.DimGray;

            GroupBox grpKaynak = new GroupBox { Text = "Çevrilecek metin", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpKaynak.Controls.Add(txtKaynak);
            grpKaynak.Controls.Add(lblKarakter);

            GroupBox grpHedef = new GroupBox { Text = "Çeviri", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpHedef.Controls.Add(txtHedef);
            grpHedef.Controls.Add(lblServis);

            TableLayoutPanel metinler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            metinler.Controls.Add(grpKaynak, 0, 0);
            metinler.Controls.Add(grpHedef, 1, 0);

            // Butonlar
            Buton(btnCevir, "Çevir", 140);
            btnCevir.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnCevir.Click += BtnCevir_Click;

            Buton(btnTemizle, "Temizle", 110);
            btnTemizle.Click += BtnTemizle_Click;

            Buton(btnKopyala, "Çeviriyi Kopyala", 150);
            btnKopyala.Click += BtnKopyala_Click;

            Buton(btnSesliOku, "Sesli Oku", 130);
            btnSesliOku.Click += BtnSesliOku_Click;
            ipucu.SetToolTip(btnSesliOku, "Çeviriyi hedef dile uygun Windows sesiyle okur");

            Label lblIpucu = new Label { Text = "İpucu: Ctrl+Enter ile de çevirebilirsiniz.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(12, 12, 3, 3) };

            FlowLayoutPanel butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(2) };
            butonlar.Controls.AddRange(new Control[] { btnCevir, btnTemizle, btnKopyala, btnSesliOku, lblIpucu });

            // Çeviri geçmişi
            lstGecmis.Dock = DockStyle.Fill;
            lstGecmis.View = View.Details;
            lstGecmis.FullRowSelect = true;
            lstGecmis.GridLines = true;
            lstGecmis.Columns.Add("Zaman", 110);
            lstGecmis.Columns.Add("Diller", 180);
            lstGecmis.Columns.Add("Metin", 320);
            lstGecmis.Columns.Add("Çeviri", 320);
            lstGecmis.DoubleClick += LstGecmis_DoubleClick;

            Buton(btnGecmisKaydet, "Geçmişi Kaydet (TXT)", 180);
            btnGecmisKaydet.Click += BtnGecmisKaydet_Click;

            Buton(btnGecmisTemizle, "Geçmişi Temizle", 140);
            btnGecmisTemizle.Click += BtnGecmisTemizle_Click;

            lblGecmisBilgi.AutoSize = true;
            lblGecmisBilgi.ForeColor = Color.DimGray;
            lblGecmisBilgi.Margin = new Padding(12, 12, 3, 3);

            FlowLayoutPanel gecmisButonlari = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(2) };
            gecmisButonlari.Controls.AddRange(new Control[] { btnGecmisKaydet, btnGecmisTemizle, lblGecmisBilgi });

            GroupBox grpGecmis = new GroupBox { Text = "Çeviri Geçmişi (bir kayda çift tıklayınca yeniden açılır)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpGecmis.Controls.Add(lstGecmis);
            grpGecmis.Controls.Add(gecmisButonlari);

            // Ana yerleşim
            TableLayoutPanel ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
            ana.Controls.Add(dilSatiri, 0, 0);
            ana.Controls.Add(metinler, 0, 1);
            ana.Controls.Add(butonlar, 0, 2);
            ana.Controls.Add(grpGecmis, 0, 3);

            lblDurum.Text = "Hazır";
            prgIstek.Style = ProgressBarStyle.Marquee;
            prgIstek.Visible = false;
            durumCubugu.Items.Add(lblDurum);
            durumCubugu.Items.Add(prgIstek);

            Controls.Add(ana);
            Controls.Add(durumCubugu);
        }

        private static Label Etiket(string metin)
        {
            return new Label { Text = metin, AutoSize = true, Margin = new Padding(8, 8, 3, 3) };
        }

        // Buton yazıya göre genişler (ekran ölçeklendirmesinde yazı kesilmesin)
        private static void Buton(Button buton, string metin, int enAzGenislik)
        {
            buton.Text = metin;
            buton.AutoSize = true;
            buton.MinimumSize = new Size(enAzGenislik, 36);
        }

        // ---------- Çeviri ----------

        private async void BtnCevir_Click(object? sender, EventArgs e)
        {
            await CevirAsync();
        }

        private async void TxtKaynak_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;   // metin kutusuna yeni satır eklenmesin
                if (btnCevir.Enabled)
                    await CevirAsync();
            }
        }

        private async Task CevirAsync()
        {
            if (cmbKaynak.SelectedItem is not Dil kaynak || cmbHedef.SelectedItem is not Dil hedef)
                return;

            // Basit kontroller istek göndermeden önce yapılır
            if (txtKaynak.Text.Trim() == "")
            {
                MessageBox.Show("Çevrilecek bir metin yazın.", "Metin yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtKaynak.Focus();
                return;
            }
            if (kaynak.Kod == hedef.Kod)
            {
                MessageBox.Show("Kaynak ve hedef dil aynı olamaz.", "Dil seçimi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            okuyucu.Durdur();
            IstekDevamEdiyor(true);
            try
            {
                // İstek beklenirken arayüz donmaz (async/await)
                CeviriSonucu sonuc = await servis.CevirAsync(txtKaynak.Text, kaynak, hedef);

                txtHedef.Text = sonuc.Ceviri;
                lblServis.Text = $"Servis: {sonuc.Servis}";
                DurumYaz($"Çevrildi: {kaynak.Ad} → {hedef.Ad}");

                GecmiseEkle(sonuc);
            }
            catch (ArgumentException ex)   // ör. çok uzun metin
            {
                MessageBox.Show(ex.Message, "Eksik veya hatalı bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DurumYaz(ex.Message);
            }
            catch (CeviriHatasi ex)        // bağlantı yok, zaman aşımı, servis hatası
            {
                MessageBox.Show(ex.Message, "Çeviri yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DurumYaz($"Çeviri yapılamadı: {ex.Message}");
            }
            finally
            {
                IstekDevamEdiyor(false);
            }
        }

        private void BtnTakas_Click(object? sender, EventArgs e)
        {
            int kaynakIndeks = cmbKaynak.SelectedIndex;
            cmbKaynak.SelectedIndex = cmbHedef.SelectedIndex;
            cmbHedef.SelectedIndex = kaynakIndeks;

            // Çeviri varsa, çeviri yeni kaynak metin olur
            if (txtHedef.Text != "")
            {
                txtKaynak.Text = txtHedef.Text;
                txtHedef.Clear();
                lblServis.Text = "";
            }
        }

        private void BtnTemizle_Click(object? sender, EventArgs e)
        {
            okuyucu.Durdur();
            txtKaynak.Clear();
            txtHedef.Clear();
            lblServis.Text = "";
            DurumYaz("Hazır");
            txtKaynak.Focus();
        }

        private void BtnKopyala_Click(object? sender, EventArgs e)
        {
            if (txtHedef.Text == "") return;
            try
            {
                Clipboard.SetText(txtHedef.Text);
                DurumYaz("Çeviri panoya kopyalandı.");
            }
            catch (ExternalException)
            {
                DurumYaz("Pano şu an kullanılamıyor, tekrar deneyin.");
            }
        }

        // ---------- Sesli okuma ----------

        private void BtnSesliOku_Click(object? sender, EventArgs e)
        {
            if (okuyucu.Okuyor)
            {
                okuyucu.Durdur();
                SesDugmesiniGuncelle();
                return;
            }

            if (txtHedef.Text.Trim() == "" || cmbHedef.SelectedItem is not Dil hedef)
                return;

            try
            {
                okuyucu.Oku(txtHedef.Text, hedef.Kod);
                DurumYaz($"Çeviri sesli okunuyor ({hedef.Ad})...");
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show($"{ex.Message}\n\nWindows Ayarlar > Zaman ve dil > Konuşma bölümünden {hedef.Ad} sesi eklenebilir.",
                                "Ses bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            SesDugmesiniGuncelle();
        }

        private void SesDugmesiniGuncelle()
        {
            btnSesliOku.Text = okuyucu.Okuyor ? "■ Durdur" : "Sesli Oku";
            btnSesliOku.Enabled = okuyucu.Okuyor || txtHedef.Text.Trim() != "";
        }

        // ---------- Çeviri geçmişi ----------

        private void GecmisiYukle()
        {
            try
            {
                gecmis.Yukle();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                DurumYaz("Önceki çeviri geçmişi okunamadı, yeni bir geçmiş başlatıldı.");
            }
            GecmisListesiniYenile();
        }

        private void GecmiseEkle(CeviriSonucu sonuc)
        {
            try
            {
                gecmis.Ekle(sonuc);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                DurumYaz("Çeviri yapıldı ancak geçmiş dosyaya kaydedilemedi.");
            }
            GecmisListesiniYenile();
        }

        private void GecmisListesiniYenile()
        {
            lstGecmis.BeginUpdate();
            lstGecmis.Items.Clear();
            foreach (GecmisKaydi kayit in gecmis.Kayitlar)
            {
                ListViewItem satir = new ListViewItem(kayit.Zaman.ToString("dd.MM HH:mm")) { Tag = kayit };
                satir.SubItems.Add($"{kayit.KaynakDil} → {kayit.HedefDil}");
                satir.SubItems.Add(kayit.KaynakMetin);
                satir.SubItems.Add(kayit.Ceviri);
                lstGecmis.Items.Add(satir);
            }
            lstGecmis.EndUpdate();

            int sayi = gecmis.Kayitlar.Count;
            lblGecmisBilgi.Text = $"{sayi} kayıt";
            btnGecmisKaydet.Enabled = sayi > 0;
            btnGecmisTemizle.Enabled = sayi > 0;
        }

        // Geçmişteki bir kayda çift tıklanınca diller ve metinler yeniden yüklenir
        private void LstGecmis_DoubleClick(object? sender, EventArgs e)
        {
            if (lstGecmis.SelectedItems.Count == 0 || lstGecmis.SelectedItems[0].Tag is not GecmisKaydi kayit)
                return;

            int kaynakIndeks = Array.FindIndex(Dil.Liste, d => d.Ad == kayit.KaynakDil);
            int hedefIndeks = Array.FindIndex(Dil.Liste, d => d.Ad == kayit.HedefDil);
            if (kaynakIndeks >= 0) cmbKaynak.SelectedIndex = kaynakIndeks;
            if (hedefIndeks >= 0) cmbHedef.SelectedIndex = hedefIndeks;

            okuyucu.Durdur();
            txtKaynak.Text = kayit.KaynakMetin;
            txtHedef.Text = kayit.Ceviri;
            lblServis.Text = $"Geçmişten yüklendi ({kayit.Zaman:dd.MM.yyyy HH:mm})";
            DurumYaz("Geçmişteki çeviri yeniden açıldı.");
        }

        private void BtnGecmisKaydet_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"ceviri-gecmisi-{DateTime.Now:yyyyMMdd-HHmm}.txt"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            try
            {
                gecmis.MetinOlarakKaydet(dlg.FileName);
                MessageBox.Show("Çeviri geçmişi kaydedildi.", "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Dosya kaydedilemedi.\n\nAyrıntı: {ex.Message}", "Kayıt hatası",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnGecmisTemizle_Click(object? sender, EventArgs e)
        {
            if (MessageBox.Show("Tüm çeviri geçmişi silinsin mi?", "Geçmişi temizle",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                gecmis.Temizle();
                DurumYaz("Çeviri geçmişi temizlendi.");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show($"Geçmiş dosyası güncellenemedi.\n\nAyrıntı: {ex.Message}", "Hata",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            GecmisListesiniYenile();
        }

        // ---------- Durum ----------

        private void IstekDevamEdiyor(bool devam)
        {
            prgIstek.Visible = devam;
            btnCevir.Enabled = !devam;
            btnCevir.Text = devam ? "Çevriliyor..." : "Çevir";
            btnTakas.Enabled = !devam;
            cmbKaynak.Enabled = !devam;
            cmbHedef.Enabled = !devam;
            Cursor = devam ? Cursors.AppStarting : Cursors.Default;
            if (devam)
                DurumYaz("Çeviri servisine istek gönderiliyor...");
        }

        private void KarakterSayisiniGuncelle()
        {
            lblKarakter.Text = $"{txtKaynak.TextLength} / {CeviriServisi.MaksimumUzunluk}";
            lblKarakter.ForeColor = txtKaynak.TextLength >= CeviriServisi.MaksimumUzunluk ? Color.Firebrick : Color.DimGray;
        }

        private void DurumYaz(string mesaj)
        {
            lblDurum.Text = mesaj;
        }

        // Ses kütüphanesinin olayları farklı bir iş parçacığından gelebilir;
        // arayüz kontrolleri yalnızca arayüz iş parçacığında güncellenir
        private void ArayuzdeCalistir(Action islem)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
                BeginInvoke(islem);
            else
                islem();
        }
    }
}
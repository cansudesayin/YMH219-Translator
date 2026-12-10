using System.Runtime.InteropServices;

namespace Translator
{
    public partial class Form1 : Form
    {
        private readonly CeviriServisi servis = new CeviriServisi();

        private readonly ComboBox cmbKaynak = new ComboBox();
        private readonly ComboBox cmbHedef = new ComboBox();
        private readonly Button btnTakas = new Button();
        private readonly TextBox txtKaynak = new TextBox();
        private readonly TextBox txtHedef = new TextBox();
        private readonly Label lblKarakter = new Label();
        private readonly Label lblServis = new Label();
        private readonly Button btnCevir = new Button();
        private readonly Button btnTemizle = new Button();
        private readonly Button btnKopyala = new Button();
        private readonly ToolTip ipucu = new ToolTip();

        private readonly StatusStrip durumCubugu = new StatusStrip();
        private readonly ToolStripStatusLabel lblDurum = new ToolStripStatusLabel();
        private readonly ToolStripProgressBar prgIstek = new ToolStripProgressBar();

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();
            FormClosing += (s, e) => servis.Dispose();
            KarakterSayisiniGuncelle();
        }

        // ---------- Arayüz ----------

        private void ArayuzuOlustur()
        {
            Text = "Çok Dilli Sözlük ve Çeviri - YMH219";
            ClientSize = new Size(1000, 560);
            MinimumSize = new Size(760, 420);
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

            Label lblIpucu = new Label { Text = "İpucu: Ctrl+Enter ile de çevirebilirsiniz.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(12, 12, 3, 3) };

            FlowLayoutPanel butonlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(2) };
            butonlar.Controls.AddRange(new Control[] { btnCevir, btnTemizle, btnKopyala, lblIpucu });

            TableLayoutPanel ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.Controls.Add(dilSatiri, 0, 0);
            ana.Controls.Add(metinler, 0, 1);
            ana.Controls.Add(butonlar, 0, 2);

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

            IstekDevamEdiyor(true);
            try
            {
                // İstek beklenirken arayüz donmaz (async/await)
                CeviriSonucu sonuc = await servis.CevirAsync(txtKaynak.Text, kaynak, hedef);

                txtHedef.Text = sonuc.Ceviri;
                lblServis.Text = $"Servis: {sonuc.Servis}";
                DurumYaz($"Çevrildi: {kaynak.Ad} → {hedef.Ad}");
            }
            catch (ArgumentException ex)   // boş metin, çok uzun metin, aynı dil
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
    }
}
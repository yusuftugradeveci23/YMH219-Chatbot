using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace YMH219_Chatbot
{
    public partial class Form1 : Form
    {
        private readonly ChatServisi _chatServisi;
        private CancellationTokenSource? _istekIptalCts;

        private RichTextBox rtbSohbet = null!;
        private TextBox txtMesaj = null!;
        private TextBox txtSistemRol = null!;
        private Button btnGonder = null!;
        private Button btnTemizle = null!;
        private Button btnKaydet = null!;
        private Label lblDurum = null!;

        public Form1()
        {
            InitializeComponent();
            ArayuzuOlustur();

            _chatServisi = new ChatServisi(
                model: "gemini-2.5-flash",
                sistemTalimati: txtSistemRol.Text);
        }

        private void ArayuzuOlustur()
        {
            Text = "YMH219-Chatbot — LLM Sohbet Asistanı";
            MinimumSize = new System.Drawing.Size(700, 480);
            Size = new System.Drawing.Size(960, 640);
            StartPosition = FormStartPosition.CenterScreen;

            var pnlUst = new Panel
            {
                Dock = DockStyle.Top,
                Height = 78,
                Padding = new Padding(12, 8, 12, 6)
            };

            var lblRol = new Label
            {
                Text = "Sistem Talimatı / Rolü:",
                AutoSize = true,
                Location = new System.Drawing.Point(12, 8)
            };

            btnKaydet = new Button
            {
                Text = "Sohbeti Kaydet (.txt)",
                Width = 150,
                Height = 32,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnKaydet.Click += BtnKaydet_Click;

            btnTemizle = new Button
            {
                Text = "Geçmişi Temizle",
                Width = 135,
                Height = 32,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnTemizle.Click += BtnTemizle_Click;

            txtSistemRol = new TextBox
            {
                Text = "Sen YMH219 Nesne Tabanlı Programlama dersi için yardımcı, net ve Türkçe yanıt veren bir sohbet asistanısın.",
                Location = new System.Drawing.Point(12, 30),
                Height = 30,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            txtSistemRol.TextChanged += (_, _) =>
            {
                if (_chatServisi != null)
                {
                    _chatServisi.SistemTalimati = txtSistemRol.Text;
                }
            };

            void UstYerlesimiGuncelle()
            {
                int sagKenar = pnlUst.ClientSize.Width - 12;
                btnKaydet.Location = new System.Drawing.Point(sagKenar - btnKaydet.Width, 29);
                btnTemizle.Location = new System.Drawing.Point(btnKaydet.Left - 8 - btnTemizle.Width, 29);
                txtSistemRol.Width = Math.Max(220, btnTemizle.Left - 8 - txtSistemRol.Left);
            }

            pnlUst.Resize += (_, _) => UstYerlesimiGuncelle();
            pnlUst.Controls.AddRange(new Control[] { lblRol, txtSistemRol, btnTemizle, btnKaydet });

            var pnlOrta = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 4, 12, 4)
            };

            rtbSohbet = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = System.Drawing.Color.White,
                Font = new System.Drawing.Font("Segoe UI", 10F),
                DetectUrls = true
            };
            pnlOrta.Controls.Add(rtbSohbet);

            var pnlAlt = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 96,
                Padding = new Padding(12, 6, 12, 10)
            };

            btnGonder = new Button
            {
                Text = "Gönder",
                Size = new System.Drawing.Size(120, 50),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnGonder.Click += async (_, _) => await MesajGonderAkisiniCalistirAsync();

            txtMesaj = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new System.Drawing.Point(12, 8),
                Height = 50,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            txtMesaj.KeyDown += TxtMesaj_KeyDown;

            lblDurum = new Label
            {
                Text = "Durum: Hazır",
                AutoSize = true,
                Location = new System.Drawing.Point(12, 66),
                ForeColor = System.Drawing.Color.DimGray,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };

            void AltYerlesimiGuncelle()
            {
                int sagKenar = pnlAlt.ClientSize.Width - 12;
                btnGonder.Location = new System.Drawing.Point(sagKenar - btnGonder.Width, 8);
                txtMesaj.Width = Math.Max(240, btnGonder.Left - 8 - txtMesaj.Left);
            }

            pnlAlt.Resize += (_, _) => AltYerlesimiGuncelle();
            pnlAlt.Controls.AddRange(new Control[] { txtMesaj, btnGonder, lblDurum });

            Controls.Add(pnlOrta);
            Controls.Add(pnlUst);
            Controls.Add(pnlAlt);

            UstYerlesimiGuncelle();
            AltYerlesimiGuncelle();
        }

        private async void TxtMesaj_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                await MesajGonderAkisiniCalistirAsync();
            }
        }

        private async Task MesajGonderAkisiniCalistirAsync()
        {
            string girdi = txtMesaj.Text.Trim();
            if (string.IsNullOrWhiteSpace(girdi))
            {
                lblDurum.Text = "Durum: Lütfen göndermek için bir mesaj yazın.";
                txtMesaj.Focus();
                return;
            }

            _istekIptalCts?.Cancel();
            _istekIptalCts?.Dispose();
            _istekIptalCts = new CancellationTokenSource();

            MesajSatiriEkle("Sen", girdi);
            txtMesaj.Clear();
            KontrolleriMesgulModunaAl(true, "Durum: Model yanıtı hazırlanıyor...");

            try
            {
                string yanit = await _chatServisi.MesajGonderAsync(girdi, _istekIptalCts.Token);
                MesajSatiriEkle("Bot", yanit);
                lblDurum.Text = "Durum: Hazır";
            }
            catch (OperationCanceledException)
            {
                MesajSatiriEkle("Sistem", "İstek iptal edildi.");
                lblDurum.Text = "Durum: İptal edildi";
            }
            finally
            {
                KontrolleriMesgulModunaAl(false, lblDurum.Text);
                txtMesaj.Focus();
            }
        }

        private void BtnTemizle_Click(object? sender, EventArgs e)
        {
            _istekIptalCts?.Cancel();
            _chatServisi.GecmisTemizle();
            rtbSohbet.Clear();
            lblDurum.Text = "Durum: Konuşma ve bağlam geçmişi temizlendi.";
            txtMesaj.Focus();
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (_chatServisi.Gecmis.Count == 0 && string.IsNullOrWhiteSpace(rtbSohbet.Text))
            {
                MessageBox.Show(
                    "Kaydedilecek bir sohbet geçmişi bulunmuyor.",
                    "Bilgi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "Sohbet Geçmişini Kaydet",
                Filter = "Metin Dosyası (*.txt)|*.txt",
                FileName = $"sohbet-gecmisi-{DateTime.Now:yyyyMMdd-HHmm}.txt",
                DefaultExt = "txt"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Tarih: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine($"Model: {_chatServisi.Model}");
                sb.AppendLine($"Sistem Talimatı: {_chatServisi.SistemTalimati}");
                sb.AppendLine(new string('-', 50));

                if (_chatServisi.Gecmis.Count > 0)
                {
                    foreach (var mesaj in _chatServisi.Gecmis)
                    {
                        string etiket = mesaj.Rol == "model" ? "Bot" : "Sen";
                        sb.AppendLine($"[{mesaj.Zaman:HH:mm:ss}] {etiket}: {mesaj.Icerik}");
                        sb.AppendLine();
                    }
                }
                else
                {
                    sb.AppendLine(rtbSohbet.Text);
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(false));
                lblDurum.Text = $"Durum: Sohbet kaydedildi ({Path.GetFileName(dialog.FileName)})";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Sohbet geçmişi kaydedilirken hata oluştu:\n{ex.Message}",
                    "Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void KontrolleriMesgulModunaAl(bool mesgul, string durumMetni)
        {
            btnGonder.Enabled = !mesgul;
            btnTemizle.Enabled = !mesgul;
            btnKaydet.Enabled = !mesgul;
            txtMesaj.ReadOnly = mesgul;
            lblDurum.Text = durumMetni;
        }

        private void MesajSatiriEkle(string gonderen, string icerik)
        {
            string zaman = DateTime.Now.ToString("HH:mm:ss");
            if (rtbSohbet.TextLength > 0)
            {
                rtbSohbet.AppendText(Environment.NewLine + Environment.NewLine);
            }

            rtbSohbet.AppendText($"[{zaman}] {gonderen}: {icerik}");
            rtbSohbet.SelectionStart = rtbSohbet.TextLength;
            rtbSohbet.ScrollToCaret();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _istekIptalCts?.Cancel();
            _istekIptalCts?.Dispose();
            _chatServisi.Dispose();
            base.OnFormClosing(e);
        }
    }
}
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrendyolProduct
{
    /// <summary>
    /// Aktarım öncesi kullanıcının SQL mi yoksa Web Servis (API) mi kullanacağını seçtiği modern diyalog penceresi
    /// </summary>
    public class AktarimYontemiSecimForm : Form
    {
        private Button btnServis;
        private Button btnSql;
        private Button btnIptal;
        private Label lblBaslik;
        private Label lblAciklama;
        private Panel pnlHeader;
        private Panel pnlServisCard;
        private Label lblServisBaslik;
        private Label lblServisAciklama;
        private Panel pnlSqlCard;
        private Label lblSqlBaslik;
        private Label lblSqlAciklama;

        public bool ServisSecildi { get; private set; }

        public AktarimYontemiSecimForm(bool varsayilanServisMi = true)
        {
            InitializeComponent();
            if (varsayilanServisMi)
            {
                btnServis.Focus();
            }
            else
            {
                btnSql.Focus();
            }
        }

        private void InitializeComponent()
        {
            this.Text = "Forza Aktarım Yöntemi Seçimi";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(540, 410);
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(162)));

            // Header Panel
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White
            };

            lblBaslik = new Label
            {
                Text = "⚡ Aktarım Yöntemini Seçiniz",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(20, 14),
                AutoSize = true
            };

            lblAciklama = new Label
            {
                Text = "Verileri Forza Web Servisi (API) üzerinden mi yoksa doğrudan SQL ile mi aktarmak istersiniz?",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(22, 42),
                AutoSize = true
            };

            pnlHeader.Controls.Add(lblBaslik);
            pnlHeader.Controls.Add(lblAciklama);
            this.Controls.Add(pnlHeader);

            // Card 1: Web Servis (API)
            pnlServisCard = new Panel
            {
                Location = new Point(20, 90),
                Size = new Size(500, 115),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            lblServisBaslik = new Label
            {
                Text = "🌐  1. Seçenek: Forza Web Servis (API) ile Aktarım [Önerilen]",
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(79, 70, 229),
                Location = new Point(14, 12),
                AutoSize = true
            };

            lblServisAciklama = new Label
            {
                Text = "Veriler FORA TEST Postman koleksiyonundaki standart API endpoint'lerine (POST)\r\ngüvenli JWT Bearer Token ile aktarılır. Veri bütünlüğü ve iş kuralları API tarafından denetlenir.",
                Font = new Font("Segoe UI", 8.25F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(16, 36),
                Size = new Size(465, 32)
            };

            btnServis = new Button
            {
                Text = "🚀  Web Servis (API) ile Aktarımı Başlat",
                Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold),
                BackColor = Color.FromArgb(79, 70, 229),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(16, 74),
                Size = new Size(465, 32)
            };
            btnServis.FlatAppearance.BorderSize = 0;
            btnServis.Click += (s, e) =>
            {
                ServisSecildi = true;
                this.DialogResult = DialogResult.Yes;
                this.Close();
            };

            pnlServisCard.Controls.Add(lblServisBaslik);
            pnlServisCard.Controls.Add(lblServisAciklama);
            pnlServisCard.Controls.Add(btnServis);
            this.Controls.Add(pnlServisCard);

            // Card 2: Doğrudan SQL Insert
            pnlSqlCard = new Panel
            {
                Location = new Point(20, 220),
                Size = new Size(500, 115),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            lblSqlBaslik = new Label
            {
                Text = "🗄️  2. Seçenek: Doğrudan SQL Insert ile Aktarım [Klasik]",
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(14, 12),
                AutoSize = true
            };

            lblSqlAciklama = new Label
            {
                Text = "Veriler doğrudan hedef SQL Server veritabanına INSERT / UPDATE sorguları\r\nçalıştırılarak yazılır. (Mevcut orijinal aktarım yöntemi)",
                Font = new Font("Segoe UI", 8.25F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(16, 36),
                Size = new Size(465, 32)
            };

            btnSql = new Button
            {
                Text = "🗄️  Doğrudan SQL ile Aktarımı Başlat",
                Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(16, 74),
                Size = new Size(465, 32)
            };
            btnSql.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnSql.Click += (s, e) =>
            {
                ServisSecildi = false;
                this.DialogResult = DialogResult.No;
                this.Close();
            };

            pnlSqlCard.Controls.Add(lblSqlBaslik);
            pnlSqlCard.Controls.Add(lblSqlAciklama);
            pnlSqlCard.Controls.Add(btnSql);
            this.Controls.Add(pnlSqlCard);

            // Cancel Button
            btnIptal = new Button
            {
                Text = "Vazgeç / İptal",
                Font = new Font("Segoe UI", 9F),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(100, 116, 139),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Location = new Point(410, 355),
                Size = new Size(110, 32),
                DialogResult = DialogResult.Cancel
            };
            btnIptal.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            this.CancelButton = btnIptal;
            this.Controls.Add(btnIptal);
        }
    }
}

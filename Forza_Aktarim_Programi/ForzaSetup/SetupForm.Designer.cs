namespace ForzaSetup
{
    partial class SetupForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.panelHeader = new System.Windows.Forms.Panel();
            this.lblHeaderSubtitle = new System.Windows.Forms.Label();
            this.lblHeaderTitle = new System.Windows.Forms.Label();
            this.grpDizin = new System.Windows.Forms.GroupBox();
            this.btnGozat = new System.Windows.Forms.Button();
            this.txtHedefKlasor = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.grpSql = new System.Windows.Forms.GroupBox();
            this.btnBaglantiTest = new System.Windows.Forms.Button();
            this.txtSifre = new System.Windows.Forms.TextBox();
            this.label5 = new System.Windows.Forms.Label();
            this.txtKullanici = new System.Windows.Forms.TextBox();
            this.label4 = new System.Windows.Forms.Label();
            this.cmbDogrulama = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.txtSunucu = new System.Windows.Forms.TextBox();
            this.label2 = new System.Windows.Forms.Label();
            this.grpDb = new System.Windows.Forms.GroupBox();
            this.chkMasaustu = new System.Windows.Forms.CheckBox();
            this.btnDbYenile = new System.Windows.Forms.Button();
            this.cmbForzaDb = new System.Windows.Forms.ComboBox();
            this.label6 = new System.Windows.Forms.Label();
            this.btnKur = new System.Windows.Forms.Button();
            this.btnIptal = new System.Windows.Forms.Button();
            this.lblDurum = new System.Windows.Forms.Label();
            this.prgKurulum = new System.Windows.Forms.ProgressBar();
            this.panelHeader.SuspendLayout();
            this.grpDizin.SuspendLayout();
            this.grpSql.SuspendLayout();
            this.grpDb.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelHeader
            // 
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(244)))), ((int)(((byte)(248)))));
            this.panelHeader.Controls.Add(this.lblHeaderSubtitle);
            this.panelHeader.Controls.Add(this.lblHeaderTitle);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(564, 65);
            this.panelHeader.TabIndex = 0;
            // 
            // lblHeaderSubtitle
            // 
            this.lblHeaderSubtitle.AutoSize = true;
            this.lblHeaderSubtitle.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblHeaderSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(70)))), ((int)(((byte)(70)))));
            this.lblHeaderSubtitle.Location = new System.Drawing.Point(16, 36);
            this.lblHeaderSubtitle.Name = "lblHeaderSubtitle";
            this.lblHeaderSubtitle.Size = new System.Drawing.Size(438, 13);
            this.lblHeaderSubtitle.TabIndex = 1;
            this.lblHeaderSubtitle.Text = "Kurulum dizinini, SQL Server bağlantısını ve Forza veritabanını (Products) belirl" +
    "eyiniz.";
            // 
            // lblHeaderTitle
            // 
            this.lblHeaderTitle.AutoSize = true;
            this.lblHeaderTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblHeaderTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(20)))), ((int)(((byte)(20)))));
            this.lblHeaderTitle.Location = new System.Drawing.Point(15, 12);
            this.lblHeaderTitle.Name = "lblHeaderTitle";
            this.lblHeaderTitle.Size = new System.Drawing.Size(255, 21);
            this.lblHeaderTitle.TabIndex = 0;
            this.lblHeaderTitle.Text = "Forza Aktarım Programı Kurulumu";
            // 
            // grpDizin
            // 
            this.grpDizin.Controls.Add(this.btnGozat);
            this.grpDizin.Controls.Add(this.txtHedefKlasor);
            this.grpDizin.Controls.Add(this.label1);
            this.grpDizin.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.grpDizin.Location = new System.Drawing.Point(16, 75);
            this.grpDizin.Name = "grpDizin";
            this.grpDizin.Size = new System.Drawing.Size(532, 60);
            this.grpDizin.TabIndex = 1;
            this.grpDizin.TabStop = false;
            this.grpDizin.Text = "1. Kurulum Hedef Klasörü";
            // 
            // btnGozat
            // 
            this.btnGozat.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnGozat.Location = new System.Drawing.Point(445, 23);
            this.btnGozat.Name = "btnGozat";
            this.btnGozat.Size = new System.Drawing.Size(75, 25);
            this.btnGozat.TabIndex = 2;
            this.btnGozat.Text = "Gözat...";
            this.btnGozat.UseVisualStyleBackColor = true;
            this.btnGozat.Click += new System.EventHandler(this.btnGozat_Click);
            // 
            // txtHedefKlasor
            // 
            this.txtHedefKlasor.Location = new System.Drawing.Point(135, 24);
            this.txtHedefKlasor.Name = "txtHedefKlasor";
            this.txtHedefKlasor.Size = new System.Drawing.Size(304, 23);
            this.txtHedefKlasor.TabIndex = 1;
            this.txtHedefKlasor.Text = "C:\\ForzaAktarimProgrami";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(15, 27);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(77, 15);
            this.label1.TabIndex = 0;
            this.label1.Text = "Hedef Klasör:";
            // 
            // grpSql
            // 
            this.grpSql.Controls.Add(this.btnBaglantiTest);
            this.grpSql.Controls.Add(this.txtSifre);
            this.grpSql.Controls.Add(this.label5);
            this.grpSql.Controls.Add(this.txtKullanici);
            this.grpSql.Controls.Add(this.label4);
            this.grpSql.Controls.Add(this.cmbDogrulama);
            this.grpSql.Controls.Add(this.label3);
            this.grpSql.Controls.Add(this.txtSunucu);
            this.grpSql.Controls.Add(this.label2);
            this.grpSql.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.grpSql.Location = new System.Drawing.Point(16, 142);
            this.grpSql.Name = "grpSql";
            this.grpSql.Size = new System.Drawing.Size(532, 160);
            this.grpSql.TabIndex = 2;
            this.grpSql.TabStop = false;
            this.grpSql.Text = "2. SQL Server Bağlantı Bilgileri";
            // 
            // btnBaglantiTest
            // 
            this.btnBaglantiTest.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBaglantiTest.Location = new System.Drawing.Point(395, 122);
            this.btnBaglantiTest.Name = "btnBaglantiTest";
            this.btnBaglantiTest.Size = new System.Drawing.Size(125, 26);
            this.btnBaglantiTest.TabIndex = 8;
            this.btnBaglantiTest.Text = "Bağlantıyı Test Et";
            this.btnBaglantiTest.UseVisualStyleBackColor = true;
            this.btnBaglantiTest.Click += new System.EventHandler(this.btnBaglantiTest_Click);
            // 
            // txtSifre
            // 
            this.txtSifre.Location = new System.Drawing.Point(135, 124);
            this.txtSifre.Name = "txtSifre";
            this.txtSifre.Size = new System.Drawing.Size(250, 23);
            this.txtSifre.TabIndex = 7;
            this.txtSifre.UseSystemPasswordChar = true;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(15, 127);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(33, 15);
            this.label5.TabIndex = 6;
            this.label5.Text = "Şifre:";
            // 
            // txtKullanici
            // 
            this.txtKullanici.Location = new System.Drawing.Point(135, 91);
            this.txtKullanici.Name = "txtKullanici";
            this.txtKullanici.Size = new System.Drawing.Size(250, 23);
            this.txtKullanici.TabIndex = 5;
            this.txtKullanici.Text = "sa";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(15, 94);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(76, 15);
            this.label4.TabIndex = 4;
            this.label4.Text = "Kullanıcı Adı:";
            // 
            // cmbDogrulama
            // 
            this.cmbDogrulama.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbDogrulama.FormattingEnabled = true;
            this.cmbDogrulama.Items.AddRange(new object[] {
            "SQL Server Doğrulaması (SQL Server Authentication)",
            "Windows Doğrulaması (Windows Authentication)"});
            this.cmbDogrulama.Location = new System.Drawing.Point(135, 58);
            this.cmbDogrulama.Name = "cmbDogrulama";
            this.cmbDogrulama.Size = new System.Drawing.Size(385, 23);
            this.cmbDogrulama.TabIndex = 3;
            this.cmbDogrulama.SelectedIndexChanged += new System.EventHandler(this.cmbDogrulama_SelectedIndexChanged);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(15, 61);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(105, 15);
            this.label3.TabIndex = 2;
            this.label3.Text = "Kimlik Doğrulama:";
            // 
            // txtSunucu
            // 
            this.txtSunucu.Location = new System.Drawing.Point(135, 25);
            this.txtSunucu.Name = "txtSunucu";
            this.txtSunucu.Size = new System.Drawing.Size(385, 23);
            this.txtSunucu.TabIndex = 1;
            this.txtSunucu.Text = ".";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(15, 28);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(114, 15);
            this.label2.TabIndex = 0;
            this.label2.Text = "Sunucu (Server / IP):";
            // 
            // grpDb
            // 
            this.grpDb.Controls.Add(this.chkMasaustu);
            this.grpDb.Controls.Add(this.btnDbYenile);
            this.grpDb.Controls.Add(this.cmbForzaDb);
            this.grpDb.Controls.Add(this.label6);
            this.grpDb.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.grpDb.Location = new System.Drawing.Point(16, 309);
            this.grpDb.Name = "grpDb";
            this.grpDb.Size = new System.Drawing.Size(532, 95);
            this.grpDb.TabIndex = 3;
            this.grpDb.TabStop = false;
            this.grpDb.Text = "3. Forza Veritabanı Seçimi";
            // 
            // chkMasaustu
            // 
            this.chkMasaustu.AutoSize = true;
            this.chkMasaustu.Checked = true;
            this.chkMasaustu.CheckState = System.Windows.Forms.CheckState.Checked;
            this.chkMasaustu.Location = new System.Drawing.Point(135, 63);
            this.chkMasaustu.Name = "chkMasaustu";
            this.chkMasaustu.Size = new System.Drawing.Size(196, 19);
            this.chkMasaustu.TabIndex = 3;
            this.chkMasaustu.Text = "Masaüstüne kısayol simgesi ekle";
            this.chkMasaustu.UseVisualStyleBackColor = true;
            // 
            // btnDbYenile
            // 
            this.btnDbYenile.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDbYenile.Location = new System.Drawing.Point(395, 26);
            this.btnDbYenile.Name = "btnDbYenile";
            this.btnDbYenile.Size = new System.Drawing.Size(125, 26);
            this.btnDbYenile.TabIndex = 2;
            this.btnDbYenile.Text = "Forza Db Listele";
            this.btnDbYenile.UseVisualStyleBackColor = true;
            this.btnDbYenile.Click += new System.EventHandler(this.btnDbYenile_Click);
            // 
            // cmbForzaDb
            // 
            this.cmbForzaDb.FormattingEnabled = true;
            this.cmbForzaDb.Location = new System.Drawing.Point(135, 28);
            this.cmbForzaDb.Name = "cmbForzaDb";
            this.cmbForzaDb.Size = new System.Drawing.Size(250, 23);
            this.cmbForzaDb.TabIndex = 1;
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(15, 31);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(119, 15);
            this.label6.TabIndex = 0;
            this.label6.Text = "Vega Db (TBLFIRMA):";
            // 
            // btnKur
            // 
            this.btnKur.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(122)))), ((int)(((byte)(204)))));
            this.btnKur.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnKur.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnKur.Font = new System.Drawing.Font("Segoe UI Semibold", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.btnKur.ForeColor = System.Drawing.Color.White;
            this.btnKur.Location = new System.Drawing.Point(286, 439);
            this.btnKur.Name = "btnKur";
            this.btnKur.Size = new System.Drawing.Size(155, 34);
            this.btnKur.TabIndex = 4;
            this.btnKur.Text = "Kurulumu Başlat";
            this.btnKur.UseVisualStyleBackColor = false;
            this.btnKur.Click += new System.EventHandler(this.btnKur_Click);
            // 
            // btnIptal
            // 
            this.btnIptal.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnIptal.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.btnIptal.Location = new System.Drawing.Point(448, 439);
            this.btnIptal.Name = "btnIptal";
            this.btnIptal.Size = new System.Drawing.Size(100, 34);
            this.btnIptal.TabIndex = 5;
            this.btnIptal.Text = "İptal";
            this.btnIptal.UseVisualStyleBackColor = true;
            this.btnIptal.Click += new System.EventHandler(this.btnIptal_Click);
            // 
            // lblDurum
            // 
            this.lblDurum.AutoEllipsis = true;
            this.lblDurum.Font = new System.Drawing.Font("Segoe UI", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.lblDurum.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(50)))), ((int)(((byte)(50)))));
            this.lblDurum.Location = new System.Drawing.Point(16, 412);
            this.lblDurum.Name = "lblDurum";
            this.lblDurum.Size = new System.Drawing.Size(532, 18);
            this.lblDurum.TabIndex = 6;
            this.lblDurum.Text = "Lütfen kurulum dizinini ve SQL Server bağlantısını yapılandırınız.";
            // 
            // prgKurulum
            // 
            this.prgKurulum.Location = new System.Drawing.Point(16, 439);
            this.prgKurulum.Name = "prgKurulum";
            this.prgKurulum.Size = new System.Drawing.Size(260, 34);
            this.prgKurulum.TabIndex = 7;
            this.prgKurulum.Visible = false;
            // 
            // SetupForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(564, 485);
            this.Controls.Add(this.prgKurulum);
            this.Controls.Add(this.lblDurum);
            this.Controls.Add(this.btnIptal);
            this.Controls.Add(this.btnKur);
            this.Controls.Add(this.grpDb);
            this.Controls.Add(this.grpSql);
            this.Controls.Add(this.grpDizin);
            this.Controls.Add(this.panelHeader);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(162)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SetupForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Forza Aktarım Programı - Kurulum Sihirbazı";
            this.Load += new System.EventHandler(this.SetupForm_Load);
            this.panelHeader.ResumeLayout(false);
            this.panelHeader.PerformLayout();
            this.grpDizin.ResumeLayout(false);
            this.grpDizin.PerformLayout();
            this.grpSql.ResumeLayout(false);
            this.grpSql.PerformLayout();
            this.grpDb.ResumeLayout(false);
            this.grpDb.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Label lblHeaderTitle;
        private System.Windows.Forms.Label lblHeaderSubtitle;
        private System.Windows.Forms.GroupBox grpDizin;
        private System.Windows.Forms.Button btnGozat;
        private System.Windows.Forms.TextBox txtHedefKlasor;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.GroupBox grpSql;
        private System.Windows.Forms.Button btnBaglantiTest;
        private System.Windows.Forms.TextBox txtSifre;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox txtKullanici;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cmbDogrulama;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.TextBox txtSunucu;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.GroupBox grpDb;
        private System.Windows.Forms.CheckBox chkMasaustu;
        private System.Windows.Forms.Button btnDbYenile;
        private System.Windows.Forms.ComboBox cmbForzaDb;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.Button btnKur;
        private System.Windows.Forms.Button btnIptal;
        private System.Windows.Forms.Label lblDurum;
        private System.Windows.Forms.ProgressBar prgKurulum;
    }
}

namespace PersonelTakip.UI;

partial class PersonelForm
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
        baslik = new Tasarim.DiyalogBasligi();
        pnlAlt = new Tasarim.DiyalogAlti();
        btnKaydet = new Tasarim.Dugme();
        btnIptal = new Tasarim.Dugme();
        lblKisiBolum = new DevExpress.XtraEditors.LabelControl();
        lblGorevBolum = new DevExpress.XtraEditors.LabelControl();
        lblUcretBolum = new DevExpress.XtraEditors.LabelControl();
        lblAd = new DevExpress.XtraEditors.LabelControl();
        txtAd = new DevExpress.XtraEditors.TextEdit();
        lblSoyad = new DevExpress.XtraEditors.LabelControl();
        txtSoyad = new DevExpress.XtraEditors.TextEdit();
        lblTur = new DevExpress.XtraEditors.LabelControl();
        cmbTur = new DevExpress.XtraEditors.ComboBoxEdit();
        lblDepartman = new DevExpress.XtraEditors.LabelControl();
        lkpDepartman = new DevExpress.XtraEditors.LookUpEdit();
        lblSube = new DevExpress.XtraEditors.LabelControl();
        lkpSube = new DevExpress.XtraEditors.LookUpEdit();
        lblIseGiris = new DevExpress.XtraEditors.LabelControl();
        dateIseGiris = new DevExpress.XtraEditors.DateEdit();
        lblUcret = new DevExpress.XtraEditors.LabelControl();
        spinUcret = new DevExpress.XtraEditors.SpinEdit();
        lblMiktar = new DevExpress.XtraEditors.LabelControl();
        spinMiktar = new DevExpress.XtraEditors.SpinEdit();
        ((System.ComponentModel.ISupportInitialize)txtAd.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)txtSoyad.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)cmbTur.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)lkpDepartman.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)lkpSube.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dateIseGiris.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dateIseGiris.Properties.CalendarTimeProperties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)spinUcret.Properties).BeginInit();
        ((System.ComponentModel.ISupportInitialize)spinMiktar.Properties).BeginInit();
        pnlAlt.SuspendLayout();
        SuspendLayout();
        // 
        // baslik
        // 
        baslik.Location = new System.Drawing.Point(0, 0);
        baslik.Name = "baslik";
        baslik.Size = new System.Drawing.Size(520, 84);
        baslik.TabStop = false;
        // 
        // lblKisiBolum
        // 
        lblKisiBolum.Appearance.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
        lblKisiBolum.Appearance.ForeColor = System.Drawing.Color.FromArgb(96, 107, 125);
        lblKisiBolum.Location = new System.Drawing.Point(24, 100);
        lblKisiBolum.Name = "lblKisiBolum";
        lblKisiBolum.Text = "KİŞİ BİLGİLERİ";
        // 
        // lblGorevBolum
        // 
        lblGorevBolum.Appearance.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
        lblGorevBolum.Appearance.ForeColor = System.Drawing.Color.FromArgb(96, 107, 125);
        lblGorevBolum.Location = new System.Drawing.Point(24, 200);
        lblGorevBolum.Name = "lblGorevBolum";
        lblGorevBolum.Text = "GÖREV";
        // 
        // lblUcretBolum
        // 
        lblUcretBolum.Appearance.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold);
        lblUcretBolum.Appearance.ForeColor = System.Drawing.Color.FromArgb(96, 107, 125);
        lblUcretBolum.Location = new System.Drawing.Point(24, 362);
        lblUcretBolum.Name = "lblUcretBolum";
        lblUcretBolum.Text = "ÜCRET";
        // 
        // lblAd
        // 
        lblAd.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblAd.Location = new System.Drawing.Point(24, 124);
        lblAd.Name = "lblAd";
        lblAd.Text = "Ad";
        // 
        // txtAd
        // 
        txtAd.Location = new System.Drawing.Point(24, 146);
        txtAd.Name = "txtAd";
        txtAd.Properties.MaxLength = 50;
        txtAd.TextChanged += Bilgi_Degisti;
        txtAd.Size = new System.Drawing.Size(224, 30);
        txtAd.TabIndex = 0;
        // 
        // lblSoyad
        // 
        lblSoyad.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblSoyad.Location = new System.Drawing.Point(272, 124);
        lblSoyad.Name = "lblSoyad";
        lblSoyad.Text = "Soyad";
        // 
        // txtSoyad
        // 
        txtSoyad.Location = new System.Drawing.Point(272, 146);
        txtSoyad.Name = "txtSoyad";
        txtSoyad.Properties.MaxLength = 50;
        txtSoyad.TextChanged += Bilgi_Degisti;
        txtSoyad.Size = new System.Drawing.Size(224, 30);
        txtSoyad.TabIndex = 1;
        // 
        // lblTur
        // 
        lblTur.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblTur.Location = new System.Drawing.Point(24, 224);
        lblTur.Name = "lblTur";
        lblTur.Text = "Personel türü";
        // 
        // cmbTur
        // 
        cmbTur.Location = new System.Drawing.Point(24, 246);
        cmbTur.Name = "cmbTur";
        cmbTur.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        cmbTur.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        cmbTur.SelectedIndexChanged += cmbTur_SelectedIndexChanged;
        cmbTur.Size = new System.Drawing.Size(224, 30);
        cmbTur.TabIndex = 2;
        // 
        // lblDepartman
        // 
        lblDepartman.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblDepartman.Location = new System.Drawing.Point(272, 224);
        lblDepartman.Name = "lblDepartman";
        lblDepartman.Text = "Departman";
        // 
        // lkpDepartman
        // 
        lkpDepartman.Location = new System.Drawing.Point(272, 246);
        lkpDepartman.Name = "lkpDepartman";
        lkpDepartman.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        lkpDepartman.Properties.DisplayMember = "Ad";
        lkpDepartman.Properties.NullText = "Seçin";
        lkpDepartman.Properties.ValueMember = "Id";
        lkpDepartman.EditValueChanged += Bilgi_Degisti;
        lkpDepartman.Size = new System.Drawing.Size(224, 30);
        lkpDepartman.TabIndex = 3;
        // 
        // lblSube
        // 
        lblSube.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblSube.Location = new System.Drawing.Point(24, 288);
        lblSube.Name = "lblSube";
        lblSube.Text = "Şube";
        // 
        // lkpSube
        // 
        lkpSube.Location = new System.Drawing.Point(24, 310);
        lkpSube.Name = "lkpSube";
        lkpSube.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        lkpSube.Properties.DisplayMember = "Ad";
        lkpSube.Properties.NullText = "Seçin";
        lkpSube.Properties.ValueMember = "Id";
        lkpSube.EditValueChanged += Bilgi_Degisti;
        lkpSube.Size = new System.Drawing.Size(224, 30);
        lkpSube.TabIndex = 4;
        // 
        // lblIseGiris
        // 
        lblIseGiris.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblIseGiris.Location = new System.Drawing.Point(272, 288);
        lblIseGiris.Name = "lblIseGiris";
        lblIseGiris.Text = "İşe giriş tarihi";
        // 
        // dateIseGiris
        // 
        dateIseGiris.Location = new System.Drawing.Point(272, 310);
        dateIseGiris.Name = "dateIseGiris";
        dateIseGiris.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        dateIseGiris.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        dateIseGiris.Properties.CalendarTimeProperties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        dateIseGiris.Size = new System.Drawing.Size(224, 30);
        dateIseGiris.TabIndex = 5;
        // 
        // lblUcret
        // 
        lblUcret.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblUcret.Location = new System.Drawing.Point(24, 386);
        lblUcret.Name = "lblUcret";
        lblUcret.Text = "Aylık ücret";
        // 
        // spinUcret
        // 
        spinUcret.Location = new System.Drawing.Point(24, 408);
        spinUcret.Name = "spinUcret";
        spinUcret.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        spinUcret.Properties.MaxValue = new decimal(new int[] { 10000000, 0, 0, 0 });
        spinUcret.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        spinUcret.Size = new System.Drawing.Size(224, 30);
        spinUcret.TabIndex = 6;
        // 
        // lblMiktar
        // 
        lblMiktar.Appearance.ForeColor = System.Drawing.Color.FromArgb(31, 41, 55);
        lblMiktar.Location = new System.Drawing.Point(272, 386);
        lblMiktar.Name = "lblMiktar";
        lblMiktar.Text = "Çalışma miktarı";
        // 
        // spinMiktar
        // 
        spinMiktar.Location = new System.Drawing.Point(272, 408);
        spinMiktar.Name = "spinMiktar";
        spinMiktar.Properties.Buttons.AddRange(new DevExpress.XtraEditors.Controls.EditorButton[] { new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Combo) });
        spinMiktar.Properties.MaxValue = new decimal(new int[] { 10000000, 0, 0, 0 });
        spinMiktar.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        spinMiktar.Size = new System.Drawing.Size(224, 30);
        spinMiktar.TabIndex = 7;
        // 
        // pnlAlt
        // 
        pnlAlt.Controls.Add(btnIptal);
        pnlAlt.Controls.Add(btnKaydet);
        pnlAlt.Location = new System.Drawing.Point(0, 460);
        pnlAlt.Name = "pnlAlt";
        pnlAlt.Size = new System.Drawing.Size(520, 64);
        pnlAlt.TabIndex = 8;
        // 
        // btnKaydet
        // 
        btnKaydet.Name = "btnKaydet";
        btnKaydet.Size = new System.Drawing.Size(110, 36);
        btnKaydet.TabIndex = 0;
        btnKaydet.Text = "Kaydet";
        btnKaydet.Click += btnKaydet_Click;
        // 
        // btnIptal
        // 
        btnIptal.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        btnIptal.Name = "btnIptal";
        btnIptal.Size = new System.Drawing.Size(96, 36);
        btnIptal.TabIndex = 1;
        btnIptal.Text = "İptal";
        // 
        // PersonelForm
        // 
        AcceptButton = btnKaydet;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        BackColor = System.Drawing.Color.White;
        CancelButton = btnIptal;
        ClientSize = new System.Drawing.Size(520, 524);
        Controls.Add(baslik);
        Controls.Add(lblKisiBolum);
        Controls.Add(lblGorevBolum);
        Controls.Add(lblUcretBolum);
        Controls.Add(lblAd);
        Controls.Add(txtAd);
        Controls.Add(lblSoyad);
        Controls.Add(txtSoyad);
        Controls.Add(lblTur);
        Controls.Add(cmbTur);
        Controls.Add(lblDepartman);
        Controls.Add(lkpDepartman);
        Controls.Add(lblSube);
        Controls.Add(lkpSube);
        Controls.Add(lblIseGiris);
        Controls.Add(dateIseGiris);
        Controls.Add(lblUcret);
        Controls.Add(spinUcret);
        Controls.Add(lblMiktar);
        Controls.Add(spinMiktar);
        Controls.Add(pnlAlt);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PersonelForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "Personel Bilgileri";
        ((System.ComponentModel.ISupportInitialize)txtAd.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)txtSoyad.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)cmbTur.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)lkpDepartman.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)lkpSube.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)dateIseGiris.Properties.CalendarTimeProperties).EndInit();
        ((System.ComponentModel.ISupportInitialize)dateIseGiris.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)spinUcret.Properties).EndInit();
        ((System.ComponentModel.ISupportInitialize)spinMiktar.Properties).EndInit();
        pnlAlt.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Tasarim.DiyalogBasligi baslik;
    private Tasarim.DiyalogAlti pnlAlt;
    private Tasarim.Dugme btnKaydet;
    private Tasarim.Dugme btnIptal;
    private DevExpress.XtraEditors.LabelControl lblKisiBolum;
    private DevExpress.XtraEditors.LabelControl lblGorevBolum;
    private DevExpress.XtraEditors.LabelControl lblUcretBolum;
    private DevExpress.XtraEditors.LabelControl lblAd;
    private DevExpress.XtraEditors.TextEdit txtAd;
    private DevExpress.XtraEditors.LabelControl lblSoyad;
    private DevExpress.XtraEditors.TextEdit txtSoyad;
    private DevExpress.XtraEditors.LabelControl lblTur;
    private DevExpress.XtraEditors.ComboBoxEdit cmbTur;
    private DevExpress.XtraEditors.LabelControl lblDepartman;
    private DevExpress.XtraEditors.LookUpEdit lkpDepartman;
    private DevExpress.XtraEditors.LabelControl lblSube;
    private DevExpress.XtraEditors.LookUpEdit lkpSube;
    private DevExpress.XtraEditors.LabelControl lblIseGiris;
    private DevExpress.XtraEditors.DateEdit dateIseGiris;
    private DevExpress.XtraEditors.LabelControl lblUcret;
    private DevExpress.XtraEditors.SpinEdit spinUcret;
    private DevExpress.XtraEditors.LabelControl lblMiktar;
    private DevExpress.XtraEditors.SpinEdit spinMiktar;
}

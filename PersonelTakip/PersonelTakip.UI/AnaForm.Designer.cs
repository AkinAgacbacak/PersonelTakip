namespace PersonelTakip.UI;

partial class AnaForm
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
        menu = new DevExpress.XtraBars.Navigation.AccordionControl();
        pnlSol = new DevExpress.XtraEditors.PanelControl();
        pnlIcerik = new DevExpress.XtraEditors.PanelControl();
        ((System.ComponentModel.ISupportInitialize)menu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)pnlSol).BeginInit();
        pnlSol.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)pnlIcerik).BeginInit();
        SuspendLayout();
        // 
        // menu
        // 
        menu.AllowItemSelection = true;
        menu.Dock = System.Windows.Forms.DockStyle.Fill;
        menu.Location = new System.Drawing.Point(0, 0);
        menu.Name = "menu";
        menu.Size = new System.Drawing.Size(236, 800);
        menu.TabIndex = 0;
        // 
        // pnlSol
        // 
        pnlSol.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        pnlSol.Controls.Add(menu);
        pnlSol.Dock = System.Windows.Forms.DockStyle.Left;
        pnlSol.Location = new System.Drawing.Point(0, 0);
        pnlSol.Name = "pnlSol";
        pnlSol.Size = new System.Drawing.Size(236, 800);
        pnlSol.TabIndex = 0;
        // 
        // pnlIcerik
        // 
        pnlIcerik.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        pnlIcerik.Dock = System.Windows.Forms.DockStyle.Fill;
        pnlIcerik.Location = new System.Drawing.Point(236, 0);
        pnlIcerik.Name = "pnlIcerik";
        pnlIcerik.Size = new System.Drawing.Size(1124, 800);
        pnlIcerik.TabIndex = 1;
        // 
        // AnaForm
        // 
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(1360, 800);
        Controls.Add(pnlIcerik);
        Controls.Add(pnlSol);
        MinimumSize = new System.Drawing.Size(1000, 640);
        Name = "AnaForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
        Text = "Personel Takip";
        ((System.ComponentModel.ISupportInitialize)menu).EndInit();
        ((System.ComponentModel.ISupportInitialize)pnlSol).EndInit();
        pnlSol.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)pnlIcerik).EndInit();
        ResumeLayout(false);
    }

    #endregion

    private DevExpress.XtraBars.Navigation.AccordionControl menu;
    private DevExpress.XtraEditors.PanelControl pnlSol;
    private DevExpress.XtraEditors.PanelControl pnlIcerik;
}

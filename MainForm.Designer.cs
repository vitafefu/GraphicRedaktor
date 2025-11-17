using System.Windows.Forms;
namespace GraphicRedaktor
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private Panel panelTools;
        private Button btnSelect;
        private Button btnRectangle;
        private Button btnEllipse;
        private Button btnLine;
        private Button btnPolygon;
        private Button btnUndo;
        private Button btnSave;
        private Button btnOpen;
        private Button btnClear;
        private Button btnRedo;
        private Button btnZoomIn;
        private Button btnZoomOut;
        private Button btnZoomReset;
        private Button btnResizeCanvas;
        private ComboBox cmbFillColor;
        private ComboBox cmbStrokeColor;
        private TrackBar trackBarOpacity;
        private Label lblOpacity;
        private Label lblFillColor;
        private Label lblStrokeColor;
        private Label lblZoom;

        private PictureBox canvas;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.panelTools = new System.Windows.Forms.Panel();
            this.btnRedo = new System.Windows.Forms.Button();
            this.btnClear = new System.Windows.Forms.Button();
            this.canvas = new System.Windows.Forms.PictureBox();
            this.btnSelect = new System.Windows.Forms.Button();
            this.btnRectangle = new System.Windows.Forms.Button();
            this.btnEllipse = new System.Windows.Forms.Button();
            this.btnLine = new System.Windows.Forms.Button();
            this.btnPolygon = new System.Windows.Forms.Button();
            this.btnUndo = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.btnOpen = new System.Windows.Forms.Button();
            this.lblFillColor = new System.Windows.Forms.Label();
            this.cmbFillColor = new System.Windows.Forms.ComboBox();
            this.lblStrokeColor = new System.Windows.Forms.Label();
            this.cmbStrokeColor = new System.Windows.Forms.ComboBox();
            this.lblOpacity = new System.Windows.Forms.Label();
            this.trackBarOpacity = new System.Windows.Forms.TrackBar();
            this.btnZoomIn = new System.Windows.Forms.Button();
            this.btnZoomOut = new System.Windows.Forms.Button();
            this.btnZoomReset = new System.Windows.Forms.Button();
            this.lblZoom = new System.Windows.Forms.Label();
            this.btnResizeCanvas = new System.Windows.Forms.Button();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
            this.panelTools.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.canvas)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBarOpacity)).BeginInit();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelTools
            // 
            this.panelTools.BackColor = System.Drawing.SystemColors.Control;
            this.panelTools.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panelTools.Controls.Add(this.btnRedo);
            this.panelTools.Controls.Add(this.btnClear);
            this.panelTools.Controls.Add(this.canvas);
            this.panelTools.Controls.Add(this.btnSelect);
            this.panelTools.Controls.Add(this.btnRectangle);
            this.panelTools.Controls.Add(this.btnEllipse);
            this.panelTools.Controls.Add(this.btnLine);
            this.panelTools.Controls.Add(this.btnPolygon);
            this.panelTools.Controls.Add(this.btnUndo);
            this.panelTools.Controls.Add(this.btnSave);
            this.panelTools.Controls.Add(this.btnOpen);
            this.panelTools.Controls.Add(this.lblFillColor);
            this.panelTools.Controls.Add(this.cmbFillColor);
            this.panelTools.Controls.Add(this.lblStrokeColor);
            this.panelTools.Controls.Add(this.cmbStrokeColor);
            this.panelTools.Controls.Add(this.lblOpacity);
            this.panelTools.Controls.Add(this.trackBarOpacity);
            this.panelTools.Controls.Add(this.btnZoomIn);
            this.panelTools.Controls.Add(this.btnZoomOut);
            this.panelTools.Controls.Add(this.btnZoomReset);
            this.panelTools.Controls.Add(this.lblZoom);
            this.panelTools.Controls.Add(this.btnResizeCanvas);
            this.panelTools.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelTools.Location = new System.Drawing.Point(0, 0);
            this.panelTools.Name = "panelTools";
            this.panelTools.Size = new System.Drawing.Size(914, 694);
            this.panelTools.TabIndex = 1;
            // 
            // btnRedo
            // 
            this.btnRedo.Location = new System.Drawing.Point(85, 47);
            this.btnRedo.Name = "btnRedo";
            this.btnRedo.Size = new System.Drawing.Size(66, 30);
            this.btnRedo.TabIndex = 17;
            this.btnRedo.Text = "Вернуть";
            this.btnRedo.UseVisualStyleBackColor = true;
            // 
            // btnClear
            // 
            this.btnClear.Location = new System.Drawing.Point(11, 83);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(140, 30);
            this.btnClear.TabIndex = 16;
            this.btnClear.Text = "Очистить";
            this.btnClear.UseVisualStyleBackColor = true;
            // 
            // canvas
            // 
            this.canvas.BackColor = System.Drawing.Color.White;
            this.canvas.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.canvas.Location = new System.Drawing.Point(157, 3);
            this.canvas.Name = "canvas";
            this.canvas.Size = new System.Drawing.Size(736, 666);
            this.canvas.TabIndex = 0;
            this.canvas.TabStop = false;
            // 
            // btnSelect
            // 
            this.btnSelect.Location = new System.Drawing.Point(11, 227);
            this.btnSelect.Name = "btnSelect";
            this.btnSelect.Size = new System.Drawing.Size(68, 30);
            this.btnSelect.TabIndex = 0;
            this.btnSelect.Text = "Выделить";
            this.btnSelect.UseVisualStyleBackColor = true;
            // 
            // btnRectangle
            // 
            this.btnRectangle.Location = new System.Drawing.Point(85, 155);
            this.btnRectangle.Name = "btnRectangle";
            this.btnRectangle.Size = new System.Drawing.Size(66, 30);
            this.btnRectangle.TabIndex = 1;
            this.btnRectangle.Text = "Прямоуг.";
            this.btnRectangle.UseVisualStyleBackColor = true;
            // 
            // btnEllipse
            // 
            this.btnEllipse.Location = new System.Drawing.Point(11, 191);
            this.btnEllipse.Name = "btnEllipse";
            this.btnEllipse.Size = new System.Drawing.Size(68, 30);
            this.btnEllipse.TabIndex = 2;
            this.btnEllipse.Text = "Эллипс";
            this.btnEllipse.UseVisualStyleBackColor = true;
            // 
            // btnLine
            // 
            this.btnLine.Location = new System.Drawing.Point(11, 155);
            this.btnLine.Name = "btnLine";
            this.btnLine.Size = new System.Drawing.Size(68, 30);
            this.btnLine.TabIndex = 3;
            this.btnLine.Text = "Линия";
            this.btnLine.UseVisualStyleBackColor = true;
            // 
            // btnPolygon
            // 
            this.btnPolygon.Location = new System.Drawing.Point(85, 191);
            this.btnPolygon.Name = "btnPolygon";
            this.btnPolygon.Size = new System.Drawing.Size(66, 30);
            this.btnPolygon.TabIndex = 4;
            this.btnPolygon.Text = "n-уг.";
            this.btnPolygon.UseVisualStyleBackColor = true;
            // 
            // btnUndo
            // 
            this.btnUndo.Location = new System.Drawing.Point(11, 47);
            this.btnUndo.Name = "btnUndo";
            this.btnUndo.Size = new System.Drawing.Size(68, 30);
            this.btnUndo.TabIndex = 5;
            this.btnUndo.Text = "Отмена";
            this.btnUndo.UseVisualStyleBackColor = true;
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(11, 11);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(68, 30);
            this.btnSave.TabIndex = 6;
            this.btnSave.Text = "Сохранить";
            this.btnSave.UseVisualStyleBackColor = true;
            // 
            // btnOpen
            // 
            this.btnOpen.Location = new System.Drawing.Point(85, 11);
            this.btnOpen.Name = "btnOpen";
            this.btnOpen.Size = new System.Drawing.Size(66, 30);
            this.btnOpen.TabIndex = 7;
            this.btnOpen.Text = "Открыть";
            this.btnOpen.UseVisualStyleBackColor = true;
            // 
            // lblFillColor
            // 
            this.lblFillColor.Location = new System.Drawing.Point(11, 309);
            this.lblFillColor.Name = "lblFillColor";
            this.lblFillColor.Size = new System.Drawing.Size(60, 20);
            this.lblFillColor.TabIndex = 8;
            this.lblFillColor.Text = "Заливка:";
            this.lblFillColor.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // cmbFillColor
            // 
            this.cmbFillColor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbFillColor.Items.AddRange(new object[] {
            "Transparent",
            "Red",
            "Blue",
            "Green",
            "Yellow",
            "Purple",
            "White",
            "Gray",
            "Black"});
            this.cmbFillColor.Location = new System.Drawing.Point(77, 310);
            this.cmbFillColor.Name = "cmbFillColor";
            this.cmbFillColor.Size = new System.Drawing.Size(76, 21);
            this.cmbFillColor.TabIndex = 9;
            // 
            // lblStrokeColor
            // 
            this.lblStrokeColor.Location = new System.Drawing.Point(11, 275);
            this.lblStrokeColor.Name = "lblStrokeColor";
            this.lblStrokeColor.Size = new System.Drawing.Size(60, 20);
            this.lblStrokeColor.TabIndex = 10;
            this.lblStrokeColor.Text = "Обводка:";
            this.lblStrokeColor.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // cmbStrokeColor
            // 
            this.cmbStrokeColor.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbStrokeColor.Items.AddRange(new object[] {
            "Black",
            "White",
            "Red",
            "Blue",
            "Green",
            "Gray",
            "Yellow",
            "Purple"});
            this.cmbStrokeColor.Location = new System.Drawing.Point(77, 276);
            this.cmbStrokeColor.Name = "cmbStrokeColor";
            this.cmbStrokeColor.Size = new System.Drawing.Size(76, 21);
            this.cmbStrokeColor.TabIndex = 11;
            // 
            // lblOpacity
            // 
            this.lblOpacity.Location = new System.Drawing.Point(11, 352);
            this.lblOpacity.Name = "lblOpacity";
            this.lblOpacity.Size = new System.Drawing.Size(80, 20);
            this.lblOpacity.TabIndex = 12;
            this.lblOpacity.Text = "Прозрачность:";
            this.lblOpacity.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // trackBarOpacity
            // 
            this.trackBarOpacity.Location = new System.Drawing.Point(83, 341);
            this.trackBarOpacity.Maximum = 100;
            this.trackBarOpacity.Name = "trackBarOpacity";
            this.trackBarOpacity.Size = new System.Drawing.Size(68, 45);
            this.trackBarOpacity.TabIndex = 13;
            this.trackBarOpacity.TickFrequency = 10;
            this.trackBarOpacity.Value = 100;
            // 
            // btnZoomIn
            // 
            this.btnZoomIn.Location = new System.Drawing.Point(11, 621);
            this.btnZoomIn.Name = "btnZoomIn";
            this.btnZoomIn.Size = new System.Drawing.Size(41, 25);
            this.btnZoomIn.TabIndex = 18;
            this.btnZoomIn.Text = "+";
            this.btnZoomIn.UseVisualStyleBackColor = true;
            // 
            // btnZoomOut
            // 
            this.btnZoomOut.Location = new System.Drawing.Point(58, 621);
            this.btnZoomOut.Name = "btnZoomOut";
            this.btnZoomOut.Size = new System.Drawing.Size(41, 25);
            this.btnZoomOut.TabIndex = 19;
            this.btnZoomOut.Text = "-";
            this.btnZoomOut.UseVisualStyleBackColor = true;
            // 
            // btnZoomReset
            // 
            this.btnZoomReset.Location = new System.Drawing.Point(105, 621);
            this.btnZoomReset.Name = "btnZoomReset";
            this.btnZoomReset.Size = new System.Drawing.Size(46, 25);
            this.btnZoomReset.TabIndex = 20;
            this.btnZoomReset.Text = "100%";
            this.btnZoomReset.UseVisualStyleBackColor = true;
            // 
            // lblZoom
            // 
            this.lblZoom.Location = new System.Drawing.Point(55, 593);
            this.lblZoom.Name = "lblZoom";
            this.lblZoom.Size = new System.Drawing.Size(50, 25);
            this.lblZoom.TabIndex = 21;
            this.lblZoom.Text = "100%";
            this.lblZoom.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // btnResizeCanvas
            // 
            this.btnResizeCanvas.Location = new System.Drawing.Point(11, 119);
            this.btnResizeCanvas.Name = "btnResizeCanvas";
            this.btnResizeCanvas.Size = new System.Drawing.Size(140, 30);
            this.btnResizeCanvas.TabIndex = 22;
            this.btnResizeCanvas.Text = "Размер холста";
            this.btnResizeCanvas.UseVisualStyleBackColor = true;
            this.btnResizeCanvas.Click += new System.EventHandler(this.btnResizeCanvas_Click);
            // 
            // statusStrip
            // 
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.statusLabel});
            this.statusStrip.Location = new System.Drawing.Point(0, 694);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(914, 22);
            this.statusStrip.TabIndex = 2;
            // 
            // statusLabel
            // 
            this.statusLabel.Name = "statusLabel";
            this.statusLabel.Size = new System.Drawing.Size(345, 17);
            this.statusLabel.Text = "Готов к работе. Выберите инструмент для начала рисования.";
            // 
            // MainForm
            // 
            this.ClientSize = new System.Drawing.Size(914, 716);
            this.Controls.Add(this.panelTools);
            this.Controls.Add(this.statusStrip);
            this.KeyPreview = true;
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Vector Drawing Editor";
            this.panelTools.ResumeLayout(false);
            this.panelTools.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.canvas)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.trackBarOpacity)).EndInit();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}

namespace ModbusControl
{
    partial class ModbusTCPClientControl
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ModbusTCPClientControl));
            this.label1 = new System.Windows.Forms.Label();
            this.lamp_normal1 = new ModbusControl.Lamp_normal();
            this.label2 = new System.Windows.Forms.Label();
            this.textBox1 = new System.Windows.Forms.TextBox();
            this.button1 = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.lamp_normal1)).BeginInit();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("等线", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label1.Location = new System.Drawing.Point(41, 9);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(37, 15);
            this.label1.TabIndex = 1;
            this.label1.Text = "通信";
            // 
            // lamp_normal1
            // 
            this.lamp_normal1.BackColor = System.Drawing.Color.Transparent;
            this.lamp_normal1.Blink = false;
            this.lamp_normal1.Image = ((System.Drawing.Image)(resources.GetObject("lamp_normal1.Image")));
            this.lamp_normal1.IsLampON = false;
            this.lamp_normal1.Location = new System.Drawing.Point(10, 4);
            this.lamp_normal1.Name = "lamp_normal1";
            this.lamp_normal1.Size = new System.Drawing.Size(25, 25);
            this.lamp_normal1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.lamp_normal1.Status0_Image = ModbusControl.Lamp.GrayLamp;
            this.lamp_normal1.Status1_Image = ModbusControl.Lamp.GreenLamp;
            this.lamp_normal1.TabIndex = 2;
            this.lamp_normal1.TabStop = false;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(95, 9);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(49, 15);
            this.label2.TabIndex = 3;
            this.label2.Text = "IP地址";
            // 
            // textBox1
            // 
            this.textBox1.Location = new System.Drawing.Point(147, 5);
            this.textBox1.Name = "textBox1";
            this.textBox1.Size = new System.Drawing.Size(165, 23);
            this.textBox1.TabIndex = 4;
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(341, 4);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(75, 25);
            this.button1.TabIndex = 5;
            this.button1.Text = "保存";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // ModbusTCPClientControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSize = true;
            this.Controls.Add(this.button1);
            this.Controls.Add(this.textBox1);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.lamp_normal1);
            this.Controls.Add(this.label1);
            this.Font = new System.Drawing.Font("等线", 9F);
            this.Name = "ModbusTCPClientControl";
            this.Size = new System.Drawing.Size(625, 36);
            ((System.ComponentModel.ISupportInitialize)(this.lamp_normal1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Label label1;
        private Lamp_normal lamp_normal1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.TextBox textBox1;
        private System.Windows.Forms.Button button1;
    }
}

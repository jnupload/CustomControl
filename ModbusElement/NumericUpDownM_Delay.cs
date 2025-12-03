using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using CustomControl;

namespace ModbusControl
{
    [ToolboxItem(true)]
    public class NumericUpDownM_Delay : NumericUpDown, IModbusRegisterAcquire
    {
        public enum Placement
        {
            Right,
            BottomRight,
            BottomLeft,
        }

        #region 数字输入框，公共存储路径初始化

        /// <summary>
        /// 是否跳过创建存储文件
        /// </summary>
        public static bool IsSkipCreateSave { get; set; } = true;
        static bool IsJsonInited;
        static string jsonFilePath;//存储值路径
        static MyJson NumericJson;

        //static NumericUpDownM()
        //{
        //    if (!EnvironmentCheck.IsDesignMode)
        //    {
        //        if (!IsSkipCreateSave)
        //        {
        //            jsonFilePath = Application.ProductName + "_NumericUpDownM_StoredValue.json";//存储值路径赋值
        //            NumericJson = new MyJson(jsonFilePath);
        //        }
        //    }
        //}

        #endregion

        private Timer timer;
        private bool IsInited = false;
        public bool IsEditing = false;
        public bool Is_Edit_Delayed = true;
        private bool isShowErrorMessage = true;
        private Color lightRed = Color.FromArgb(255, 128, 128);
        private Color backColor;
        private Color foreColor;
        Button button;
        public event Action Editing;
        public event Action<decimal> SetValue;
        public event Action<NumericUpDownM_Delay> DownButtonClick;
        public event Action<NumericUpDownM_Delay> UpButtonClick;
        private Func<bool> FinishInput;

        public NumericUpDownM_Delay()
        {
            ForeColor = Color.Blue;
            this.Maximum = decimal.MaxValue;
            this.Minimum = decimal.MinValue;

            if (EnvironmentCheck.IsDesignMode)
                return;

            if (!IsJsonInited)
            {
                if (!IsSkipCreateSave)
                {
                    IsJsonInited = true;

                    string storagePath = $"{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)}/{Application.ProductName}/StoredValue";
                    if (!System.IO.Directory.Exists(storagePath))
                    {
                        System.IO.Directory.CreateDirectory(storagePath);
                    }
                    jsonFilePath = $"{storagePath}/NumericUpDownM_Delay_Public.json";//存储值路径赋值
                    NumericJson = new MyJson(jsonFilePath);
                }
            }
            InitAtOnce();
            AddInit();
        }

        internal DateTime InitTime;

        private void InitByTime(object sender, EventArgs args)
        {
            if (DateTime.Now.Subtract(InitTime).TotalMilliseconds >= 2200)
            {
                Init_Delay(null, null);
            }
        }

        private void AddInit()
        {
            // 依赖事件触发初始化，定时器作为保底，RemoveInit放在初始化方法体中
            //
            // 本控件Visible == false
            // 不在容器中时 ParentForm == Parent
            // 1. 先触发一次VisibleChanged，能拿到其它属性，拿不到ParentForm，Visible为false；
            // 2. 再触发一次ParentChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 3. 延迟初始化可以拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到Parent和其它属性，拿不到Parent`s Parent，拿不到ParentForm，Visible为false，Parent的Visible为true；
            // 3. 延迟初始化可以拿到全部属性。
            //
            // 本控件Visible == true
            // 不在容器中时 ParentForm == Parent
            // 1. 先触发一次ParentChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 2. 再触发一次VisibleChanged，能拿到ParentForm(未初始化)和其它属性，Visible为false，ParentForm的Visible为false；
            // 3. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 4. 最后触发Paint，能拿到全部属性。
            // 在容器中时，预设容器 Visible = true
            // 1. 先触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true；
            // 2. 再触发一次VisibleChanged，能拿到全部属性，Visible全为true；
            // 3. 再触发一次Invalidated，能拿到全部属性，Visible全为true；
            // 4. 最后触发Paint，能拿到全部属性。

            // 容器Visible = true时，VisibleChanged 在所有情况下都能拿到其它属性，但是Visible属性未必为真值(先期值跟随容器)，Parent、Parent`s Parent、ParentForm 未必能拿到；
            // 容器Visible = false时，不会触发VisibleChanged，只会触发一次ParentChanged，能拿到Parent(未初始化)，拿不到Parent`s Parent，拿不到ParentForm，拿不到其它属性(为初始值)，Visible为true，Parent的Visible为true。

            this.ParentChanged += Init_Delay;
            this.VisibleChanged += Init_Delay;
            this.Invalidated += Init_Delay;
            this.Paint += Init_Delay;

            InitTime = DateTime.Now;
            UniversalToolsM.UniversalTimer.Tick += InitByTime;
        }

        private void RemoveInit()
        {
            this.ParentChanged -= Init_Delay;
            this.VisibleChanged -= Init_Delay;
            this.Invalidated -= Init_Delay;
            this.Paint -= Init_Delay;

            UniversalToolsM.UniversalTimer.Tick -= InitByTime;
        }

        /// <summary>
        /// 当前对象的ID，使用窗体名和控件名组合而成
        /// hashCode每次启动后可能变化，故不采用
        /// </summary>
        protected string ThisName
        {
            get
            {
                Stack<string> _stack = new Stack<string>();
                StringBuilder _strb = new StringBuilder();
                Control _parent = this.Parent;
                while (_parent != null)
                {
                    if (!string.IsNullOrWhiteSpace(_parent.Name))
                    {
                        _stack.Push(_parent.Name);
                    }
                    _parent = _parent.Parent;
                }
                while (_stack.Count > 0)
                {
                    _strb.Append(_stack.Pop());
                    _strb.Append("_");
                }
                _strb.Append(this.Name);
                return _strb.ToString();
            }
        }

        /// <summary>
        /// 超限后是否恢复为最大值
        /// </summary>
        [Description("超上限后是否恢复为最大值"), Browsable(true), Category("自定义数据限制")]
        public bool IsRestoreMaxValue { get; set; }

        /// <summary>
        /// 超限后是否恢复为最小值
        /// </summary>
        [Description("超下限后是否恢复为最小值"), Browsable(true), Category("自定义数据限制")]
        public bool IsRestoreMinValue { get; set; }

        /// <summary>
        /// 最大值
        /// </summary>
        [Description("最大值"), Browsable(true), Category("自定义数据限制")]
        public decimal MaxValue
        {
            get => _MaxValue;
            set
            {
                _MaxValue = value;
                if (Value > _MaxValue)
                {
                    Value = _MaxValue;
                    if (IsInited)
                    {
                        FinishInput();
                    }
                }
            }
        }
        private decimal _MaxValue = 1000;

        /// <summary>
        /// 最小值
        /// </summary>
        [Description("最小值"), Browsable(true), Category("自定义数据限制")]
        public decimal MinValue
        {
            get => _MinValue;
            set
            {
                _MinValue = value;
                if (Value < _MinValue)
                {
                    Value = _MinValue;
                    if (IsInited)
                    {
                        FinishInput();
                    }
                }
            }
        }
        private decimal _MinValue = 0;

        /// <summary>
        /// 缓存值，保存上一次的合法值，若新输入值不符合上下限，则恢复缓存值为显示值
        /// </summary>
        private decimal ValueTemp = 0;

        /// <summary>
        /// 是否自动存储值
        /// </summary>
        [Description("自动存储开关"), Browsable(true), Category("自定义功能")]
        public bool IsAutoSaveValue { get; set; } = false;

        /// <summary>
        /// 读取与写入地址相同
        /// </summary>
        [Description("读取与写入是否使用同一个地址"), Browsable(true), Category("自定义显示控制")]
        public bool IsSameRead { get; set; } = true;

        /// <summary>
        /// 是否在选中控件时显示编辑状态
        /// </summary>
        [Description("是否在选中控件时显示编辑状态"), Browsable(true), Category("自定义显示控制")]
        public bool IsShowEditingStatusWhenEnterOrClick { get; set; } = false;

        /// <summary>
        /// 确认按钮的显示位置
        /// </summary>
        [Description("确认按钮的显示位置"), Browsable(true), Category("自定义显示控制")]
        public Placement ConfirmButtonPlacement { get; set; } = Placement.Right;

        private void InitAtOnce()
        {
            timer = new Timer();
            timer.Interval = RecoveryDelay * 1000;

            timer.Tick += (o, arg) =>
            {
                timer.Stop();
                Is_Edit_Delayed = true;
            };

            Editing += () =>
            {
                timer.Stop();
                BackColor = lightRed;
                ForeColor = Color.Black;
                IsEditing = true;
                Is_Edit_Delayed = false;
                button.Visible = true;
                button.BringToFront();
            };

            FinishInput += () =>
            {
                //值验证
                bool is_verified = Verified();
                if (is_verified)
                {
                    ValueTemp = Value;
                    WriteValue();

                    if (RecoveryDelay > 0)
                    {
                        timer.Interval = RecoveryDelay * 1000;
                        timer.Start();
                    }
                    else
                    {
                        Is_Edit_Delayed = true;
                    }
                }
                else
                {
                    if (RestoreValue())
                    {
                        WriteValue();
                    }

                    Is_Edit_Delayed = true;
                }

                RestoreDisplayStatus();
                return is_verified;
            };
        }

        /// <summary>
        /// 使用定时器延时初始化，否则当前控件名无法读取，且初始化Value值与上下限会冲突
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Init_Delay(object sender, EventArgs e)
        {
            //NumricUpdown需要根据ParentForm确认ThisName
            if (ParentForm is null || string.IsNullOrEmpty(ParentForm.Text))
            {
                return;
            }

            RemoveInit();

            backColor = BackColor;
            foreColor = ForeColor;

            if (IsShowEditingStatusWhenEnterOrClick)
            {
                Enter += (o, args) =>
                {
                    if (ReadOnly)
                        return;

                    Editing();
                };
                Click += (o, args) =>
                {
                    if (ReadOnly)
                        return;

                    Editing();
                };
            }

            Leave += (o, arg) =>
            {
                if (ReadOnly)
                    return;

                if (IsEditing || BackColor == lightRed)
                {
                    FinishInput();
                }
            };

            KeyPress += (o, arg) =>
            {
                if (ReadOnly)
                    return;

                if (arg.KeyChar == (char)Keys.Enter)
                {
                    FinishInput();
                    arg.Handled = true;
                    arg.KeyChar = (char)Keys.D0;
                }
                else
                {
                    Editing();
                }
            };




            //保留Value初始化值
            ValueTemp = Value;

            if (IsAutoSaveValue)
            {
                //ThisName设置完成，可以读取
                string resultString = NumericJson?.ReadValue(ThisName);
                if (resultString != null)
                {
                    decimal.TryParse(resultString, out ValueTemp);
                }
            }

            //判断初始值范围
            if (ValueTemp > MaxValue || ValueTemp < MinValue)
            {
                ValueTemp = MinValue;
            }

            //初始化值
            Value = ValueTemp;


            button = new Button() { Text = "确认" };
            button.MinimumSize = new Size(40, 20);
            button.Height = this.Height;
            if (this.Width < 70 && ConfirmButtonPlacement != Placement.Right)
            {
                button.Width = this.Width;
            }
            else
            {
                button.Width = 70;
            }
            //button.Font = new Font(this.Font.FontFamily, this.Font.Size);
            button.Font = new Font(this.Font.FontFamily, button.Font.Size);

            if (ConfirmButtonPlacement == Placement.BottomRight)
            {
                button.Location = new Point(this.Location.X + this.Width - button.Width, this.Location.Y + this.Height);//下右
            }
            else if (ConfirmButtonPlacement == Placement.BottomLeft)
            {
                button.Location = new Point(this.Location.X, this.Location.Y + this.Height);//下左
            }
            else
            {
                button.Location = new Point(this.Location.X + this.Width, this.Location.Y + this.Height - button.Height);//右下
            }

            button.Visible = false;
            button.MouseDown += (o, eventArg) =>
            {
                this.Focus();
                RestoreDisplayStatus();
            };

            this.Parent.Controls.Add(button);

            IsInited = true;
        }

        /// <summary>
        /// 判断值是否符合上下限
        /// </summary>
        private bool Verified()
        {
            if (Value > MaxValue || Value < MinValue)
            {
                if (isShowErrorMessage)
                {
                    MessageBox.Show(Parent.Text + $"输入值{Value}超出范围\n" + $"上限:{MaxValue}, 下限:{MinValue}");
                }
                return false;
            }
            else
            {
                return true;
            }
        }

        private bool RestoreValue()
        {
            if (Value > MaxValue)
            {
                if (IsRestoreMaxValue)
                {
                    Value = MaxValue;
                    return true;
                }
            }
            else if (Value < MinValue)
            {
                if (IsRestoreMinValue)
                {
                    Value = MinValue;
                    return true;
                }
            }

            Value = ValueTemp;
            return false;
        }

        private void WriteValue()
        {
            if (IsAutoSaveValue)
            {
                SaveValue();
            }

            SetValue?.Invoke(Value);
        }

        /// <summary>
        /// 恢复显示状态
        /// </summary>
        private void RestoreDisplayStatus()
        {
            BackColor = backColor;
            ForeColor = foreColor;
            IsEditing = false;
            this.BeginInvoke(HideButtonAction);
        }

        private Action HideButtonAction => () => button.Hide();

        /// <summary>
        /// 手动设定值
        /// </summary>
        /// <param name="num">设定值</param>
        public bool ManualSetValue(decimal num)
        {
            timer.Stop();
            Is_Edit_Delayed = false;

            if (this.Value != num)
                this.Value = num;

            isShowErrorMessage = false;
            bool result = FinishInput();
            isShowErrorMessage = true;

            return result;
        }

        /// <summary>
        /// 手动设定值
        /// </summary>
        public bool ManualSetValue()
        {
            return ManualSetValue(this.Value);
        }

        public void SetValueAndTemp(decimal dec)
        {
            this.Value = dec;
            this.ValueTemp = this.Value;
        }

        public override void DownButton()
        {
            if (ReadOnly)
                return;
            Editing();

            base.DownButton();

            FinishInput();
            DownButtonClick?.Invoke(this);
        }

        public override void UpButton()
        {
            if (ReadOnly)
                return;
            Editing();

            base.UpButton();

            FinishInput();
            UpButtonClick?.Invoke(this);
        }


        /// <summary>
        /// 保存值
        /// </summary>
        public void SaveValue()
        {
            NumericJson.InsertValue(ThisName, this.Value);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            //重写空方法关闭滚轮输入
        }

        /// <summary>
        /// 输入新值之后，刷新实时值的间隔
        /// </summary>
        [Description("输入值后的延迟刷新间隔，值为0时关闭延迟刷新"), Browsable(true), Category("自定义显示控制")]
        public int RecoveryDelay
        {
            get => _RecoveryDelay;
            set
            {
                _RecoveryDelay = value < 0 ? 0 : value;
            }
        }
        private int _RecoveryDelay = 4;


        /// <summary>
        /// 小数位数
        /// </summary>
        [Description("固定小数位数"), Browsable(true), Category("自定义数据转换")]
        public new byte DecimalPlaces
        {
            get => _DecimalPlaces;
            set
            {
                base.DecimalPlaces = value;
                _DecimalPlaces = value;

                if (EnvironmentCheck.IsDesignMode)
                    this.Text = MinValue.ToString($"F{_DecimalPlaces}");
            }
        }
        private byte _DecimalPlaces = 0;

        [Description("Modbus寄存器类型"), Browsable(true), Category("自定义Modbus参数")]
        public ModbusRegisterType RegisterType
        {
            get => _RegisterType;
            set
            {
                if (value == ModbusRegisterType._3x || value == ModbusRegisterType._4x)
                {
                    _RegisterType = value;
                }
            }
        }
        private ModbusRegisterType _RegisterType = ModbusRegisterType._4x;

        [Description("Modbus数据类型"), Browsable(true), Category("自定义Modbus参数")]
        public ModbusDataType DataType
        {
            get => _DataType;
            set
            {
                if (value != ModbusDataType.Bool)
                {
                    _DataType = value;
                }
            }
        }
        private ModbusDataType _DataType = ModbusDataType.UInt16;

        [Description("Modbus地址"), Browsable(true), Category("自定义Modbus参数")]
        public ushort ModbusAddress { get; set; }
    }
}

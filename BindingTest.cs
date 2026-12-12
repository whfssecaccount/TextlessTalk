using System;
using System.Drawing;
using System.Windows.Forms;

// The window sees local key presses. Only TextlessTalk's global shortcut handler
// can confirm a binding, including a right Alt tap after release.
internal sealed class BindingTest : Form, IMessageFilter {
    readonly Keys target;
    readonly Label key, result, count;
    readonly Timer timeout = new Timer { Interval=500 };
    int hits;
    bool waiting;
    readonly Color blue=Color.FromArgb(22,97,184);
    readonly Color green=Color.FromArgb(0,113,82);
    Label Line(string text,int y,int height,float size,bool bold) {
        var label=new Label { Text=text, TextAlign=ContentAlignment.MiddleCenter,
            Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular) };
        label.SetBounds(22,y,436,height);
        Controls.Add(label);
        return label;
    }
    Button ButtonAt(string title,int x,int width,DialogResult action) {
        var button=new Button {Text=title,DialogResult=action,BackColor=Color.White,FlatStyle=FlatStyle.Flat};
        button.SetBounds(x,300,width,38);
        button.FlatAppearance.BorderColor=Color.LightSteelBlue;
        Controls.Add(button);
        return button;
    }
    public BindingTest(Keys binding) {
        target=binding;
        Text="TextlessTalk  ·  测试绑定";
        Font=new Font("Microsoft YaHei UI",10);
        BackColor=Color.FromArgb(245,248,252);
        ForeColor=Color.FromArgb(28,46,66);
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterParent;
        MaximizeBox=MinimizeBox=false;
        ClientSize=new Size(480,360);
        Line("当前绑定    "+Shortcut.Name(binding),15,34,13,true);
        Line("请在此窗口按键测试。不会录音或修改剪贴板。",50,26,10,false).ForeColor=Color.SlateGray;
        key=Line("",92,76,20,true);
        key.BackColor=Color.White;
        result=Line("",178,38,11,true);
        count=Line("",224,40,12,false);
        CancelButton=ButtonAt("返回设置",22,112,DialogResult.Cancel);
        ButtonAt("重新测试",145,112,DialogResult.None).Click+=delegate { ResetTest(); };
        var done=ButtonAt("完成并退出设置",278,180,DialogResult.OK);
        done.BackColor=blue;
        done.ForeColor=Color.White;
        timeout.Tick+=delegate {
            timeout.Stop();
            if (waiting) {
                result.ForeColor=Color.Firebrick;
                result.Text="按键已识别，但没有收到全局快捷键信号";
            }
        };
        ResetTest();
    }
    void ResetTest() {
        hits=0;
        waiting=false;
        timeout.Stop();
        key.Text="等待按键";
        key.ForeColor=Color.SlateGray;
        result.Text=target==Keys.RMenu?"单按右 Alt，松开后确认":"请按下当前绑定的快捷键";
        result.ForeColor=blue;
        count.Text="成功触发  0  次";
    }
    public void Confirm(bool sound=true) {
        waiting=false;
        timeout.Stop();
        key.Text=Shortcut.Name(target);
        key.ForeColor=result.ForeColor=green;
        result.Text="绑定成功  ·  已收到全局快捷键信号";
        count.Text="成功触发  "+(++hits)+"  次";
        if (sound) Chime.Play(true);
    }
    internal static Keys Decode(Keys k,long bits,Keys mods) {
        bool right=(bits & 0x1000000)!=0;
        if (k==Keys.Menu) return (right?Keys.RMenu:Keys.LMenu) | (mods & ~Keys.Alt);
        if (k==Keys.ControlKey) return right?Keys.RControlKey:Keys.LControlKey;
        if (k==Keys.ShiftKey) return ((bits>>16)&255)==54?Keys.RShiftKey:Keys.LShiftKey;
        return mods | k;
    }
    static string Display(Keys k) {
        if ((k & Keys.KeyCode)==Keys.RMenu && k!=Keys.RMenu) return Shortcut.Name(k).Replace("RMenu","右 Alt");
        if ((k & Keys.KeyCode)==Keys.LMenu && k!=Keys.LMenu) return Shortcut.Name(k).Replace("LMenu","左 Alt");
        switch(k) {
            case Keys.LMenu:return "左 Alt";
            case Keys.LControlKey:return "左 Ctrl";
            case Keys.RControlKey:return "右 Ctrl";
            case Keys.LShiftKey:return "左 Shift";
            case Keys.RShiftKey:return "右 Shift";
            default:return Shortcut.Name(k);
        }
    }
    internal void Preview(Keys k) {
        timeout.Stop();
        waiting=k==target;
        key.Text=Display(k);
        key.ForeColor=blue;
        bool valid=Shortcut.Valid(k);
        result.ForeColor=valid?blue:Color.DarkGoldenrod;
        result.Text=waiting?(k==Keys.RMenu?"已检测到右 Alt，请松开":"正在确认全局快捷键"):
            valid?"支持此快捷键，与当前绑定不同":"已检测到，当前按法不支持绑定";
        if (waiting && k!=Keys.RMenu) timeout.Start();
    }
    public bool PreFilterMessage(ref Message m) {
        if (!ContainsFocus || (m.Msg!=0x100 && m.Msg!=0x104 && m.Msg!=0x101 && m.Msg!=0x105)) return false;
        Keys k=(Keys)m.WParam.ToInt32();
        long bits=m.LParam.ToInt64();
        if (k==Keys.Escape || (k==Keys.F4 && ModifierKeys==Keys.Alt)) return false;
        if ((m.Msg&1)==0) {
            if ((bits&0x40000000)==0) Preview(Decode(k,bits,ModifierKeys));
        } else if (waiting && k==Keys.Menu && (bits&0x1000000)!=0) timeout.Start();
        return true;
    }
    protected override void OnShown(EventArgs args) {
        base.OnShown(args);
        Application.AddMessageFilter(this);
    }
    protected override void Dispose(bool disposing) {
        if (disposing) { Application.RemoveMessageFilter(this); timeout.Dispose(); }
        base.Dispose(disposing);
    }
}

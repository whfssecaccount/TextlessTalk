using System;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Shortcut {
    public const Keys Default = Keys.Control | Keys.Alt | Keys.Space;
    const string Path = @"HKEY_CURRENT_USER\Software\TextlessTalk";
    public static Keys Load() {
        try {
            var key = (Keys)(int)Registry.GetValue(Path,"Shortcut", (int)Default);
            if (Valid(key)) return key;
        } catch (Exception) {}
        return Default;
    }
    public static void Save(Keys key) { Registry.SetValue(Path,"Shortcut",(int)key); }
    public static uint Mods(Keys key) {
        return 0x4000u | ((key & Keys.Alt)!=0 ? 1u : 0u) |
            ((key & Keys.Control)!=0 ? 2u : 0u) | ((key & Keys.Shift)!=0 ? 4u : 0u);
    }
    public static bool Valid(Keys key) {
        if (key==Keys.RMenu) return true;
        Keys k = key & Keys.KeyCode;
        if (k == Keys.F12 || key == (Keys.Alt | Keys.F4) ||
            key == (Keys.Control | Keys.V) || key == (Keys.Control | Keys.C) ||
            key == (Keys.Control | Keys.X) || key == (Keys.Control | Keys.Z)) return false;
        if (k >= Keys.F1 && k <= Keys.F24) return true;
        return (key & (Keys.Alt | Keys.Control)) != 0 &&
            ((k >= Keys.A && k <= Keys.Z) || (k >= Keys.D0 && k <= Keys.D9) ||
            (k >= Keys.NumPad0 && k <= Keys.NumPad9) || k == Keys.Space);
    }
    public static string Name(Keys key) {
        if (key==Keys.RMenu) return "右 Alt";
        Keys k = key & Keys.KeyCode;
        return ((key & Keys.Control)!=0 ? "Ctrl + " : "") +
            ((key & Keys.Alt)!=0 ? "Alt + " : "") + ((key & Keys.Shift)!=0 ? "Shift + " : "") +
            (k == Keys.Space ? "空格" : k >= Keys.D0 && k <= Keys.D9 ? k.ToString().Substring(1) : k.ToString());
    }
}

internal static class Chime {
    static readonly SoundPlayer up = new SoundPlayer(Wave(true)), down = new SoundPlayer(Wave(false));
    public static MemoryStream Wave(bool rising) {
        const int rate = 24000, n = 2160;
        var stream = new MemoryStream();
        var w = new BinaryWriter(stream);
        w.Write("RIFF".ToCharArray()); w.Write(36 + n*4); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate*2);
        w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n*4);
        for (int note=0; note<2; note++) {
            double f = (note == 0) == rising ? 587.33 : 880;
            for (int i=0; i<n; i++) {
                double env = Math.Min(1, i/150.0) * Math.Pow(1-i/(double)n,1.5);
                w.Write((short)(6400 * env * Math.Sin(2*Math.PI*f*i/rate)));
            }
        }
        stream.Position = 0;
        return stream;
    }
    public static void Play(bool start) {
        try { (start ? up : down).Play(); }
        catch (Exception) { /* Audio output is optional. */ }
    }
}

internal sealed class Settings : Form {
    readonly ShortcutBox field = new ShortcutBox { ReadOnly=true, TextAlign=HorizontalAlignment.Center, ShortcutsEnabled=false };
    readonly Label info = new Label();
    Keys choice, active;
    Button test;
    Button AddButton(string title,int x,int y,int width,EventHandler action) {
        var b = new Button { Text=title, FlatStyle=FlatStyle.Flat, BackColor=Color.White };
        b.FlatAppearance.BorderColor=Color.FromArgb(206,215,225);
        b.SetBounds(x,y,width,36);
        b.Click += action;
        Controls.Add(b);
        return b;
    }
    void Choose(Keys key) {
        choice=key;
        if (test!=null) test.Text=choice==active?"测试绑定":"保存并测试";
        field.Text=Shortcut.Name(key);
        info.Text="可单按右 Alt 或 F1–F11，也可使用 Ctrl / Alt 组合键";
        info.ForeColor=Color.SlateGray;
    }
    void Error(string text) { info.Text=text; info.ForeColor=Color.Firebrick; }
    public Settings(Keys current, Func<Keys,string> apply, bool conflict, Func<bool> runTest=null) {
        Text="TextlessTalk  ·  录音设置";
        Font=new Font("Microsoft YaHei UI",10);
        BackColor=Color.FromArgb(246,248,251);
        ForeColor=Color.FromArgb(28,46,66);
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=MinimizeBox=false;
        ClientSize=new Size(460,414);
        active=conflict?Keys.None:current;
        var title=new Label {Text="开始 / 停止录音", Font=new Font(Font.FontFamily,14,FontStyle.Bold)};
        title.SetBounds(24,18,390,32);
        Controls.Add(title);
        var hint=new Label {Text="点击下方输入框，直接按下想用的快捷键。"};
        hint.SetBounds(24,56,415,25);
        Controls.Add(hint);
        field.Font=new Font(Font.FontFamily,16,FontStyle.Bold);
        field.BackColor=Color.White;
        field.SetBounds(24,88,276,42);
        test=AddButton("测试绑定",310,88,126,delegate {
            string error=apply(choice);
            if (error!=null) { Error(error); field.Focus(); return; }
            active=choice;
            Choose(active);
            if (runTest!=null && runTest()) Close();
            else field.Focus();
        });
        test.ForeColor=Color.FromArgb(22,97,184);
        Controls.Add(field);
        info.SetBounds(24,134,420,45);
        Controls.Add(info);
        field.RightAlt=delegate { Choose(Keys.RMenu); };
        AddButton("用右 Alt",334,182,102,delegate { Choose(Keys.RMenu); field.Focus(); });
        Choose(current);
        if (conflict) Error("当前快捷键已被占用，请换一个。");
        field.KeyDown += delegate(object sender,KeyEventArgs e) {
            e.SuppressKeyPress=true;
            if (e.KeyCode==Keys.ControlKey || e.KeyCode==Keys.Menu || e.KeyCode==Keys.ShiftKey) return;
            if (Shortcut.Valid(e.KeyData)) Choose(e.KeyData);
            else Error("该按键不支持或已保留，请试试 F8 或 Ctrl + Alt + S。");
        };
        AddButton("▷  试听开始音",24,182,145,delegate {Chime.Play(true);});
        AddButton("▷  试听停止音",179,182,145,delegate {Chime.Play(false);});
        var folder=new TextBox {ReadOnly=true,Text=History.Folder};
        folder.SetBounds(24,270,294,32);
        Controls.Add(folder);
        var caption=new Label {Text="录音保存位置  ·  M4A（AAC）",AutoSize=true};
        caption.Location=new Point(24,240);
        Controls.Add(caption);
        AddButton("更改目录",328,265,108,delegate {
            using(var picker=new FolderBrowserDialog {SelectedPath=folder.Text,Description="选择保存目录，确认后立即生效"}) {
                if(picker.ShowDialog(this)!=DialogResult.OK)return;
                try { History.Folder=picker.SelectedPath; folder.Text=History.Folder; }
                catch(Exception ex) { MessageBox.Show(ex.Message,"无法设置目录"); }
            }
        });
        var open=new LinkLabel {Text="打开录音历史",AutoSize=true};
        open.Location=new Point(24,310);
        open.Click+=delegate { History.Open(); };
        Controls.Add(open);
        AddButton("恢复默认",24,356,106,delegate {Choose(Shortcut.Default); field.Focus();});
        CancelButton=AddButton("取消",226,356,90,delegate {Close();});
        var save=AddButton("保存",326,356,110,delegate {
            string error=apply(choice);
            if (error==null) Close(); else {Error(error); field.Focus();}
        });
        save.BackColor=Color.FromArgb(22,97,184);
        save.ForeColor=Color.White;
        AcceptButton=save;
        ActiveControl=field;
    }
}
internal sealed class AltTap {
    bool held, combined;
    public bool Update(bool right, bool released, bool otherHeld) {
        if (!right) { if (held) combined=true; return false; }
        if (!released) {
            if (!held) combined=otherHeld;
            held=true;
            return false;
        }
        bool trigger=held && !combined && !otherHeld;
        held=false;
        return trigger;
    }
}
internal sealed class ShortcutBox : TextBox {
    public Action RightAlt;
    readonly AltTap tap=new AltTap();
    protected override void WndProc(ref Message m) {
        if (m.Msg==0x100 || m.Msg==0x101 || m.Msg==0x104 || m.Msg==0x105) {
            bool right=m.WParam.ToInt32()==18 && (m.LParam.ToInt64() & 0x1000000)!=0;
            if (tap.Update(right,(m.Msg&1)!=0,(ModifierKeys & (Keys.Control|Keys.Shift))!=0))
                RightAlt();
            if (right) return;
        }
        base.WndProc(ref m);
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows.Forms;
internal sealed class TextlessTalk : Form {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

    readonly NotifyIcon tray = new NotifyIcon();
    readonly ToolStripMenuItem retry = new ToolStripMenuItem("重新复制上次录音");
    readonly Timer timer = new Timer { Interval = 100 };
    readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
    Recorder engine;
    Duck duck;
    string last;
    bool busy;
    readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
    DateTime deadline;
    PasteOnce paste;
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x80; return cp; }
    }

    // Sample the actual right Alt state independently of scan codes and WM_INPUT.
    readonly Timer altTimer=new Timer { Interval=10 };
    readonly ToolStripMenuItem manual=new ToolStripMenuItem("开始录音");
    AltTap tap=new AltTap();
    bool altDown;
    static bool Down(Keys key) { return GetAsyncKeyState((int)key)<0; }
    void ResetTap() {
        tap=new AltTap();
        altDown=Down(Keys.RMenu);
        if (altDown) tap.Update(true,false,true);
    }
    bool Register(Keys key,int id) {
        if (key!=Keys.RMenu) return RegisterHotKey(Handle,id,Shortcut.Mods(key),(uint)(key & Keys.KeyCode));
        ResetTap();
        altTimer.Start();
        return true;
    }
    void Remove(Keys key,int id) {
        if (key==Keys.RMenu) altTimer.Stop();
        else UnregisterHotKey(Handle,id);
    }
    static bool ChordHeld() {
        // Ignore mouse buttons, toggles and the generic Alt state.
        for (int k=8;k<=254;k++) {
            if (k!=18 && k!=165 && GetAsyncKeyState(k)<0) return true;
        }
        return false;
    }
    void CheckAlt(object sender,EventArgs e) {
        bool down=Down(Keys.RMenu);
        if (down) {
            if (!altDown) tap.Update(true,false,ChordHeld());
            else if (ChordHeld()) tap.Update(false,false,false);
            altDown=true;
        } else if (altDown) {
            altDown=false;
            if (tap.Update(true,true,ChordHeld())) Toggle();
        }
    }
    Keys hotkey = Shortcut.Load();
    int binding;
    bool editing;
    readonly ToolStripMenuItem settings = new ToolStripMenuItem();
    void RefreshKey() {
        string name = binding == 0 ? "未绑定" : Shortcut.Name(hotkey);
        settings.Text = "录音设置…    " + name;
        tray.Text = "TextlessTalk · " + name;
    }
    string Bind(Keys key) {
        if (binding != 0 && hotkey == key) return null;
        int next = binding == 1 ? 2 : 1;
        if (!Register(key,next))
            return "该快捷键已被占用，请换一个。";
        try { Shortcut.Save(key); }
        catch (Exception) {
            Remove(key,next);
            return "无法保存设置，请检查当前账户权限。";
        }
        if (binding != 0) Remove(hotkey,binding);
        binding = next;
        hotkey = key;
        RefreshKey();
        return null;
    }
    BindingTest tester;
    bool RunTest() {
        using (var page=new BindingTest(hotkey)) {
            tester=page;
            ResetTap();
            try { return page.ShowDialog(Form.ActiveForm)==DialogResult.OK; }
            finally { tester=null; ResetTap(); }
        }
    }
    void Edit() {
        if (editing || engine != null || busy) return;
        paste=null;
        editing = true;
        tray.Text="TextlessTalk · 设置中，录音暂停";
        Hide();
        try { using (var dialog = new Settings(hotkey,Bind,binding==0,RunTest)) dialog.ShowDialog(); }
        finally { editing = false; ResetTap(); RefreshKey(); }
    }

    public TextlessTalk() {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(25, 38, 52);
        ForeColor = Color.White;
        Font = new Font("Microsoft YaHei UI", 11);
        ClientSize = new Size(380, 50);
        Controls.Add(status);
        CreateHandle();
        altTimer.Tick+=CheckAlt;
        if (Register(hotkey,1)) binding=1;
        var menu = new ContextMenuStrip();
        settings.Click += delegate { Edit(); };
        manual.Click+=delegate { BeginInvoke(new Action(Toggle)); };
        menu.Items.Add(manual);
        menu.Items.Add(settings);
        menu.Opening += delegate {
            manual.Enabled=!editing && !busy;
            manual.Text=engine==null?"开始录音":"停止录音";
            settings.Enabled = !editing && engine == null && !busy; };
        tray.DoubleClick += delegate { Edit(); };
        menu.Items.Add("打开录音历史",null,delegate { History.Open(); });
        retry.Enabled = false;
        retry.Click += delegate { Copy(); };
        menu.Items.Add(retry);
        menu.Items.Add("退出", null, delegate { Application.ExitThread(); });
        tray.ContextMenuStrip = menu;
        tray.Icon = SystemIcons.Application;
        RefreshKey();
        tray.Visible = true;
        timer.Tick += Tick;
        timer.Start();
        if (binding!=0 && Array.IndexOf(Environment.GetCommandLineArgs(),"--test-binding")>=0)
            BeginInvoke(new Action(delegate { editing=true; try { RunTest(); } finally { editing=false; RefreshKey(); } }));
        else if (binding == 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "--settings") >= 0) BeginInvoke(new Action(Edit));

    }

    void Notice(string message, int seconds) {
        status.Text = message;
        var area = Screen.FromHandle(GetForegroundWindow()).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width)/2, area.Bottom - Height - 65);
        deadline = DateTime.UtcNow.AddSeconds(seconds);
        Show();
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x312 && hotkey!=Keys.RMenu && binding != 0 && m.WParam.ToInt32() == binding) {

            Toggle();
            return;
        }
        base.WndProc(ref m);
    }

    void Toggle() {
        if (tester!=null) {
            if (tester.ContainsFocus) tester.Confirm();
            return;
        }
        if(editing || busy)return;
        busy=true;
        try { if(engine==null) StartRecording(); else Finish(true); }
        finally { busy=false; }
    }
    internal static string RecordingStatus(TimeSpan duration,int level,bool duckFailed) {
        int bars=Math.Min(10,(int)Math.Ceiling(Math.Sqrt(level/32768.0)*10));
        return "●  录音 "+duration.ToString(@"mm\:ss")+"   "+new string('▮',bars)+new string('▯',10-bars)
            +(duckFailed?"  降音量异常":"  再按停止");
    }
    void StartRecording() {
        paste=null;
        Hide();
        try {
            duck=new Duck();
            engine=new Recorder(History.Folder);
            elapsed.Restart();
            retry.Enabled=false;
            Chime.Play(true);
            tray.Text=RecordingStatus(elapsed.Elapsed,0,duck.Failed);
            Notice(tray.Text,120);
        } catch(Exception ex) {
            Finish(false);
            MessageBox.Show(ex.Message,"无法开始录音");
        }
    }
    void Finish(bool copy) {
        var rec=engine;
        if(rec!=null && !Disposing) {
            Hide();
            RefreshKey();
        }
        engine=null;
        elapsed.Stop();
        try {
            if(rec!=null) rec.Dispose();
        } catch(Exception ex) {
            if(copy) Notice("写入失败  "+ex.Message,6);
            return;
        } finally {
            if(duck!=null) { duck.Dispose(); duck=null; }
            retry.Enabled=last!=null;
        }
        if(rec==null || !copy) return;
        Chime.Play(false);
        if(!File.Exists(rec.Filename)) { Notice("没有收到音频，请检查默认麦克风",5); return; }
        string editor=PasteOnce.Editor();
        last=M4a.Export(rec.Filename);
        retry.Enabled=true;
        Copy(rec.Peak<=8,editor);
    }
    internal static DataObject AudioFile(string file) {
        var data=new DataObject();
        data.SetFileDropList(new System.Collections.Specialized.StringCollection {file});
        return data;
    }
    void Copy(bool silent=false,string editor=null) {
        paste=null;
        if(!File.Exists(last)) { Notice("找不到上次录音，请打开录音历史",4); return; }
        try {
            Clipboard.SetDataObject(AudioFile(last),true,5,60);
            if(editor!=null)paste=new PasteOnce(editor,last);
            if(silent) Notice("录音几乎无声，请检查麦克风静音键",4);
            else if(Path.GetExtension(last)!=".m4a") Notice("M4A 转换失败，已保留 WAV",4);
        } catch(Exception) { Notice("已保存，剪贴板忙，请从托盘重新复制",5); }
    }
    void Tick(object sender,EventArgs args) {
        if(busy)return;
        if(engine==null) {
            if(Visible && DateTime.UtcNow>=deadline) Hide();
            if(paste!=null) {
                var job=paste;
                paste=null;
                if(!job.Poll(hotkey))paste=job;
            }
            return;
        }
        if(elapsed.Elapsed.TotalSeconds>=120) { Toggle(); return; }
        try {
            engine.Pump(false);
            status.Text=RecordingStatus(elapsed.Elapsed,engine.Level,duck.Failed);
            tray.Text=status.Text;
        } catch(Exception ex) {
            Finish(false);
            Notice("录音中断  "+ex.Message,6);
        }
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {
            timer.Dispose();
            if (IsHandleCreated && binding!=0) Remove(hotkey,binding);
            altTimer.Dispose();
            Finish(false);
            tray.Dispose();
        }
        base.Dispose(disposing);
    }

    [STAThread] static void Main() {
        bool first;
        using (var single = new System.Threading.Mutex(true, @"Local\TextlessTalk.Tray", out first)) {
        if (!first) { MessageBox.Show("TextlessTalk 已在运行，双击托盘图标可设置快捷键。", "TextlessTalk"); return; }
        Application.EnableVisualStyles();
        try { using (var app = new TextlessTalk()) Application.Run(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "TextlessTalk"); }
        }
    }
}

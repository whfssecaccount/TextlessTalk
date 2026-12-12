using System.Windows.Forms;
using System;
using System.IO;

class Tests {
    static bool Shows(Form page,string text) {
        foreach(Control control in page.Controls) if(control.Text.Contains(text)) return true;
        return false;
    }
    [STAThread] static int Main(string[] args) {
        var quiet=TextlessTalk.RecordingStatus(TimeSpan.Zero,0,false);
        var loud=TextlessTalk.RecordingStatus(TimeSpan.FromSeconds(67),32768,false);
        if(!quiet.Contains("00:00") || !quiet.Contains(new string('▯',10)) ||
           !loud.Contains("01:07") || !loud.Contains(new string('▮',10)))return 19;
        Console.WriteLine("Recording timer and meter passed");
        var paste=new PasteOnce("editor","audio.m4a",42);
        if(!paste.Consume("editor","audio.m4a",42) || paste.Consume("editor","audio.m4a",42) ||
            new PasteOnce(null,"a",1).Consume(null,"a",1) ||
            new PasteOnce("x","a",1).Consume("y","a",1) ||
            new PasteOnce("x","a",1).Consume("x","b",1) ||
            new PasteOnce("x","a",1).Consume("x","a",2))return 18;
        Console.WriteLine("One-shot paste and focus/clipboard guards passed");
        using(var page=new BindingTest(Keys.RMenu)) {
            page.Preview(BindingTest.Decode(Keys.Menu,0,Keys.Alt));
            if(!Shows(page,"左 Alt") || !Shows(page,"不支持")) return 9;
            page.Preview(BindingTest.Decode(Keys.F8,0,Keys.None));
            if(!Shows(page,"F8") || !Shows(page,"不同")) return 10;
            page.Preview(BindingTest.Decode(Keys.Menu,0x1000000,Keys.Alt));
            if(!Shows(page,"请松开") || !Shows(page,"成功触发  0")) return 11;
            page.Confirm(false);
            if(!Shows(page,"绑定成功") || !Shows(page,"成功触发  1")) return 12;
            page.Confirm(false);
            if(!Shows(page,"成功触发  2")) return 13;
        }
        Console.WriteLine("Test page preview, match and counter passed");
        var tap=new AltTap();
        if (!Shortcut.Valid(Keys.RMenu) || Shortcut.Name(Keys.RMenu)!="右 Alt" ||
            tap.Update(false,false,false) || tap.Update(false,true,false) ||
            tap.Update(true,false,false) || tap.Update(true,false,false) || !tap.Update(true,true,false) ||
            tap.Update(true,true,false) || tap.Update(true,false,true) || tap.Update(true,true,false) ||
            tap.Update(true,false,false) || tap.Update(false,false,false) || tap.Update(true,true,false)) return 8;
        Console.WriteLine("Right Alt tap, repeat, left Alt and chords passed");
        if (!Shortcut.Valid(Keys.F8) || !Shortcut.Valid(Keys.Control | Keys.Alt | Keys.S) ||
            Shortcut.Valid(Keys.Control | Keys.V) || Shortcut.Valid(Keys.A) ||
            Shortcut.Mods(Shortcut.Default) != 0x4003) return 4;
        using (var a = Chime.Wave(true))
        using (var b = Chime.Wave(false)) {
            new System.Media.SoundPlayer(a).Load();
            new System.Media.SoundPlayer(b).Load();
            if (a.Length != 8684 || b.Length != a.Length || a.ToArray()[60]==b.ToArray()[60]) return 5;
        }
        Keys saved = Keys.None;
        using (var dialog = new Settings(Shortcut.Default,delegate(Keys k){ saved=k; return "conflict"; },false)) {
            foreach (System.Windows.Forms.Control c in dialog.Controls) {
                if (!(c is ShortcutBox)) continue;
                typeof(System.Windows.Forms.Control).GetMethod("OnKeyDown",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .Invoke(c,new object[]{new System.Windows.Forms.KeyEventArgs(Keys.F8)});
                if (c.Text!="F8") return 6;
            }
            var button = (System.Windows.Forms.Button)dialog.AcceptButton;
            typeof(System.Windows.Forms.Button).GetMethod("OnClick",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(button,new object[]{EventArgs.Empty});
            if (saved!=Keys.F8 || dialog.IsDisposed) return 7;
        }
        Console.WriteLine("Shortcut capture, simulated conflict, PCM cues passed");
        using(var stream=new MemoryStream()) {
            Recorder.Header(stream,88200);
            if(stream.Length!=44 || BitConverter.ToInt32(stream.ToArray(),40)!=88200) return 14;
        }
        string sample=Path.GetFullPath("voice.m4a");
        if(Array.IndexOf(args,"-Encode")>=0) {
            string source=Path.GetFullPath("bin/编码测试 "+Guid.NewGuid().ToString("N")+".wav");
            using(var output=new FileStream(source,FileMode.CreateNew))
            using(var writer=new BinaryWriter(output)) {
                Recorder.Header(output,88200);
                for(int i=0;i<44100;i++)writer.Write((short)(5000*Math.Sin(i*2*Math.PI*440/44100)));
            }
            sample=M4a.Export(source);
            bool ok=!File.Exists(source) && File.Exists(sample) && Path.GetExtension(sample)==".m4a";
            if(File.Exists(sample)) File.Delete(sample);
            if(!ok)return 17;
            Console.WriteLine("M4A export + decode passed");
        }
        var data=TextlessTalk.AudioFile(sample);
        if(data.GetFileDropList()[0]!=sample || data.ContainsText()) return 15;
        Console.WriteLine("WAV header + clipboard file payload passed");
        if(Array.IndexOf(args,"-Mic")<0)return 0;
        var duck=new Duck();
        string path=null;
        try {
            Console.WriteLine("Sessions lowered: "+duck.Count+" failure: "+duck.Failed);
            using(var rec=new Recorder(Path.GetFullPath("bin"))) {
                path=rec.Filename;
                var clock=System.Diagnostics.Stopwatch.StartNew();
                while(clock.ElapsedMilliseconds<1990) {rec.Pump(false); System.Threading.Thread.Sleep(10);}
                Console.WriteLine("Peak: "+rec.Peak);
            }
            var wav=File.ReadAllBytes(path);
            Console.WriteLine("WAV bytes: "+wav.Length);
            if(wav.Length<140000 || BitConverter.ToInt32(wav,40)!=wav.Length-44)return 16;
        } finally {
            duck.Dispose();
            Console.WriteLine("Sessions restored: "+duck.Restored+" failure: "+duck.Failed);
            if(path!=null && File.Exists(path))File.Delete(path);
        }
        return 0;
    }
}

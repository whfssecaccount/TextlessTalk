using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

internal static class History {
    const string Root=@"HKEY_CURRENT_USER\Software\TextlessTalk";
    public static string Folder {
        get {
            var folder=Registry.GetValue(Root,"Recordings",null) as string;
            return String.IsNullOrEmpty(folder)?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Recordings"):folder;
        }
        set { Directory.CreateDirectory(value); Registry.SetValue(Root,"Recordings",value); }
    }
    public static void Open() {
        try { Directory.CreateDirectory(Folder); System.Diagnostics.Process.Start("explorer.exe","\""+Folder+"\""); }
        catch(Exception ex) { System.Windows.Forms.MessageBox.Show(ex.Message,"打开录音目录失败"); }
    }
}

internal sealed class Recorder : IDisposable {
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {
        public ushort tag,channels;
        public uint rate,bytes;
        public ushort align,bits,extra;
    }
    [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr h,uint id,ref Format fmt,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr h,IntPtr p,uint size);
    [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr h,IntPtr p,uint size);
    [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr h,IntPtr p,uint size);
    [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr h);
    [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr h);
    [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr h);
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)] static extern uint waveInGetErrorText(uint code,StringBuilder text,uint length);
    static void Check(uint error) {
        if(error==0)return;
        var msg=new StringBuilder(256);
        waveInGetErrorText(error,msg,256);
        throw new IOException("麦克风错误 "+error+"  "+msg);
    }
    const int block=8192,rate=44100;
    static readonly int header=IntPtr.Size==8?48:32;
    readonly IntPtr[] slots=new IntPtr[16];
    readonly byte[] data=new byte[block];
    IntPtr handle;
    FileStream output;
    int index;
    public int Peak {get;private set;}
    public int Level {get;private set;}
    public string Filename {get;private set;}
    public Recorder(string folder) {
        Directory.CreateDirectory(folder);
        Filename=Path.Combine(folder,"TextlessTalk_"+DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss_fff")+".wav");
        try {
            output=new FileStream(Filename,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
            Header(output,0);
            var fmt=new Format {tag=1,channels=1,rate=rate,bytes=rate*2,align=2,bits=16};
            Check(waveInOpen(out handle,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
            for(int i=0;i<slots.Length;i++) {
                var p=slots[i]=Marshal.AllocHGlobal(header+block);
                Marshal.Copy(new byte[header],0,p,header);
                Marshal.WriteIntPtr(p,IntPtr.Add(p,header));
                Marshal.WriteInt32(p,IntPtr.Size,block);
                Check(waveInPrepareHeader(handle,p,(uint)header));
                Check(waveInAddBuffer(handle,p,(uint)header));
            }
            Check(waveInStart(handle));
        } catch { Dispose(); throw; }
    }
    internal static void Header(Stream stream,int length) {
        stream.Position=0;
        var w=new BinaryWriter(stream,Encoding.ASCII,true);
        w.Write("RIFF".ToCharArray()); w.Write(length+36); w.Write("WAVEfmt ".ToCharArray());
        w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate*2);
        w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(length);
        w.Flush();
    }
    public void Pump(bool final) {
        for(int i=0;i<slots.Length;i++) {
            var p=slots[index];
            if(p==IntPtr.Zero || (Marshal.ReadInt32(p,IntPtr.Size*2+8)&1)==0) break;
            int n=Marshal.ReadInt32(p,IntPtr.Size+4);
            if(n>0) {
                Marshal.Copy(IntPtr.Add(p,header),data,0,n);
                output.Write(data,0,n);
                int max=0;
                for(int j=0;j+1<n;j+=2) max=Math.Max(max,Math.Abs((int)BitConverter.ToInt16(data,j)));
                Level=max;
                Peak=Math.Max(Peak,max);
            }
            index=(index+1)%slots.Length;
            if(!final) Check(waveInAddBuffer(handle,p,(uint)header));
        }
    }
    public void Dispose() {
        try {
            if(handle!=IntPtr.Zero) {
                try { Check(waveInReset(handle)); Pump(true); }
                finally {
                    foreach(var p in slots) if(p!=IntPtr.Zero && waveInUnprepareHeader(handle,p,(uint)header)==0) Marshal.FreeHGlobal(p);
                    waveInClose(handle);
                    handle=IntPtr.Zero;
                }
            }
        } finally {
            if(output!=null) {
                var file=output;
                output=null;
                long n;
                using(file) { n=file.Length-44; if(n>0) Header(file,checked((int)n)); }
                if(n<=0) File.Delete(Filename);
            }
        }
    }
}

internal static class M4a {
    static string Encoder() {
        string local=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
        if(File.Exists(local)) return local;
        foreach(string dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')) {
            string root=dir.Trim().Trim('"');
            if(!Path.IsPathRooted(root)) continue;
            string path=Path.Combine(root,"ffmpeg.exe");
            if(File.Exists(path)) return path;
        }
        return null;
    }
    static bool Run(string exe,string args) {
        var start=new System.Diagnostics.ProcessStartInfo(exe,"-nostdin -hide_banner -loglevel error -xerror "+args);
        start.UseShellExecute=false;
        start.CreateNoWindow=true;
        using(var p=System.Diagnostics.Process.Start(start)) {
            if(!p.WaitForExit(20000)) { p.Kill(); p.WaitForExit(); return false; }
            return p.ExitCode==0;
        }
    }
    // Only call for a new recording. Never replace an existing history entry.
    public static string Export(string wav) {
        string target=Path.ChangeExtension(wav,".m4a");
        string temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            string exe=Encoder();
            if(exe==null || File.Exists(target)) return wav;
            if(!Run(exe,"-n -i \""+wav+"\" -map 0:a:0 -c:a aac -profile:a aac_low -b:a 96k -movflags +faststart -f ipod \""+temp+"\"")) return wav;
            if(new FileInfo(temp).Length<256 ||
                !Run(exe,"-i \""+temp+"\" -map 0:a:0 -abort_on empty_output -f null -")) return wav;
            File.Move(temp,target);
        } catch(Exception) { return wav; }
        finally { try { if(File.Exists(temp)) File.Delete(temp); } catch(IOException) {} }
        try { File.Delete(wav); } catch(Exception) { /* Both files remain usable. */ }
        return target;
    }
}

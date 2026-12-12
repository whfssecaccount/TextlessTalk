using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Core Audio session volumes on the default multimedia output. Never change
// the endpoint master level or the mute state.
internal sealed class Duck : IDisposable {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Endpoints { void Skip(); void Default(int flow,int role,out Device device); }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Device { void Activate(ref Guid iid,int context,IntPtr param,[MarshalAs(UnmanagedType.IUnknown)] out object result); }
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Manager { void Skip1(); void Skip2(); void Sessions(out ListSessions sessions); }
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ListSessions { void Count(out int n); void Item(int i,[MarshalAs(UnmanagedType.IUnknown)] out object session); }
    [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Session {
        void State(out int state); void S2(); void S3(); void S4(); void S5();
        void S6(); void S7(); void S8(); void S9(); void S10(); void S11(); void Pid(out int pid);
    }
    [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface Volume { void Set(float value,ref Guid context); void Get(out float value); }
    readonly Dictionary<Volume,float> levels=new Dictionary<Volume,float>();
    Guid context=Guid.NewGuid();
    public int Count { get { return levels.Count; } }
    public int Restored {get;private set;}
    public bool Failed {get;private set;}
    public Duck() {
        try {
            Device device;
            ((Endpoints)new Devices()).Default(0,1,out device);
            Guid id=typeof(Manager).GUID;
            object manager;
            device.Activate(ref id,23,IntPtr.Zero,out manager);
            ListSessions list;
            ((Manager)manager).Sessions(out list);
            int n;
            list.Count(out n);
            int self=System.Diagnostics.Process.GetCurrentProcess().Id;
            for(int i=0;i<n;i++) {
                try {
                    object item;
                    list.Item(i,out item);
                    int pid,state;
                    ((Session)item).Pid(out pid);
                    ((Session)item).State(out state);
                    if(pid==self || pid==0 || state!=1) continue;
                    var v=(Volume)item;
                    float original;
                    v.Get(out original);
                    if(original<=0 || levels.ContainsKey(v)) continue;
                    levels.Add(v,original);
                    v.Set(original*0.2f,ref context);
                } catch(Exception) { Failed=true; }
            }
        } catch(Exception) { Failed=true; }
    }
    public void Dispose() {
        foreach(var pair in levels) {
            try {
                float current;
                pair.Key.Get(out current);
                if(Math.Abs(current-pair.Value*0.2f)>0.0001f) continue;
                pair.Key.Set(pair.Value,ref context);
                pair.Key.Get(out current);
                if(Math.Abs(current-pair.Value)<0.0001f) Restored++;
                else Failed=true;
            } catch(Exception) { Failed=true; }
        }
        levels.Clear();
    }
}

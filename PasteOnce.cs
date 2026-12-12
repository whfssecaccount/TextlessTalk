using System;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;

internal sealed class PasteOnce {
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    readonly string target, path;
    readonly uint version;
    readonly DateTime expires=DateTime.UtcNow.AddSeconds(1);
    bool used;
    public PasteOnce(string editor,string file) {
        target=editor;
        path=file;
        version=GetClipboardSequenceNumber();
    }
    public static string Editor() {
        try {
            IntPtr window=GetForegroundWindow();
            var e=AutomationElement.FocusedElement;
            if(window==IntPtr.Zero || e==null)return null;
            var c=e.Current;
            if(!c.IsEnabled || !c.HasKeyboardFocus || c.IsPassword ||
               (c.ControlType!=ControlType.Edit && c.ControlType!=ControlType.Document))return null;
            object p;
            if(e.TryGetCurrentPattern(ValuePattern.Pattern,out p)) {
                if(((ValuePattern)p).Current.IsReadOnly)return null;
            } else if(e.TryGetCurrentPattern(TextPattern.Pattern,out p)) {
                var readOnly=((TextPattern)p).DocumentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
                if(!false.Equals(readOnly))return null;
            } else return null;
            int[] id=e.GetRuntimeId();
            if(id==null || id.Length==0 || window!=GetForegroundWindow()) return null;
            return window+"/"+c.ProcessId+"/"+String.Join(".",id);
        } catch(Exception) { return null; }
    }
    static bool Released(Keys shortcut) {
        if(GetAsyncKeyState((int)(shortcut & Keys.KeyCode))<0)return false;
        foreach(int k in new int[]{16,17,18,91,92,86})
            if(GetAsyncKeyState(k)<0)return false;
        return true;
    }
    internal bool Consume(string editor,string file,uint sequence) {
        if(used)return false;
        used=true;
        return !String.IsNullOrEmpty(target) && target==editor && file==path &&
            sequence!=0 && sequence==version && DateTime.UtcNow<expires;
    }
    internal PasteOnce(string editor,string file,uint sequence) {
        target=editor; path=file; version=sequence;
    }
    // True means finished, including when the target or clipboard has changed.
    public bool Poll(Keys shortcut) {
        try {
            if(used || DateTime.UtcNow>=expires || version!=GetClipboardSequenceNumber())return true;
            if(!Released(shortcut))return false;
            var files=Clipboard.GetFileDropList();
            if(files.Count!=1)return true;
            string editor=Editor();
            if(Released(shortcut) && Consume(editor,files[0],GetClipboardSequenceNumber()))
                SendKeys.SendWait("^v");
        } catch(Exception) { /* Leave the file on the clipboard. */ }
        return true;
    }
}

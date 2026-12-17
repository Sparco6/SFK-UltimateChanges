using System;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class MenuInputShield
{
    // EventSystem.Update processes only current. Disabling native systems can also disable shared input actions.
    EventSystem original;
    GameObject editorSystem;
    bool acquired;
    public void Acquire()
    {
        if(acquired)return;acquired=true;original=EventSystem.current;
        try
        {
            editorSystem=new GameObject("Ultimate Changes input",typeof(EventSystem),typeof(StandaloneInputModule));
            UnityEngine.Object.DontDestroyOnLoad(editorSystem);
            Maintain();
        }
        catch{Release();throw;}
    }
    public void Maintain()
    {
        if(!acquired||editorSystem==null)return;
        var own=editorSystem.GetComponent<EventSystem>();
        if(EventSystem.current!=own)EventSystem.current=own;
    }
    public void Release()
    {
        if(!acquired)return;acquired=false;
        var editor=editorSystem;editorSystem=null;
        try{if(editor!=null){editor.SetActive(false);UnityEngine.Object.Destroy(editor);}}
        catch(Exception ex){Debug.LogException(ex);}
        if(original!=null&&original.isActiveAndEnabled)EventSystem.current=original;
        original=null;
    }
}
public sealed class UCNumberField
{
    internal Action submit;
    internal UnityEngine.UI.Text label;
    internal string raw;
    internal string text {get{return raw;}set{raw=value;Render(false);}}
    static string Display(string value,int start,int end,bool editing){
        if(!editing)return value;
        return start==end?value.Insert(end,"|"):"[ "+value+" ]";
    }
    internal void Render(bool editing){label.text=Display(raw,a,b,editing);}
    internal string original;
    internal int a,b;
    internal void Begin(){original=text;a=0;b=text.Length;}
    static string ReplaceSelection(string value,int a,int b,string input,out int cursor){
        int start=Math.Min(a,b),end=Math.Max(a,b);
        string next=value.Substring(0,start)+input.Replace(',','.')+value.Substring(end);
        cursor=start+input.Length;
        return next;
    }
    static Key Digit(int n,bool pad){
        return pad?Key.Numpad0+n:n==0?Key.Digit0:Key.Digit1+(n-1);
    }
    internal void Type(string key){
        text=Change(text,key,ref a,ref b);
    }
    static string Change(string value,string key,ref int a,ref int b){
        int left=Math.Min(a,b),right=Math.Max(a,b);
        if(key=="all"){a=0;b=value.Length;return value;}
        if(key=="left"){a=b=a==b?Math.Max(0,b-1):left;return value;}
        if(key=="right"){a=b=a==b?Math.Min(value.Length,b+1):right;return value;}
        if(key=="home"){a=b=0;return value;}
        if(key=="end"){a=b=value.Length;return value;}
        if(key=="back"||key=="del"){
            if(left==right){
                if(key=="back")left=Math.Max(0,left-1);
                else right=Math.Min(value.Length,right+1);
            }
            key="";
        }
        int pos;
        string next=ReplaceSelection(value,left,right,key,out pos);
        if(next.Length>24||next.IndexOfAny(new[]{'\r','\n','\t'})>=0)return value;
        a=b=pos;
        return next;
    }
    static bool Press(Key key,KeyCode legacy){
        if(Keyboard.current!=null&&Keyboard.current[key].wasPressedThisFrame)return true;
        try{return UnityEngine.Input.GetKeyDown(legacy);}catch(InvalidOperationException){return false;}
    }
    internal string ReadKey(){
        if(!Application.isFocused)return null;
        // Escape is routed once by the dashboard, including when a field is selected.
        if(Press(Key.Enter,KeyCode.Return)||Press(Key.NumpadEnter,KeyCode.KeypadEnter))return "apply";
        var k=Keyboard.current;
        if(k!=null&&k.ctrlKey.isPressed){
            if(Press(Key.A,KeyCode.A))return "all";
            if(Press(Key.V,KeyCode.V)){
                string clip=(GUIUtility.systemCopyBuffer??"").Trim();
                if(clip.Length==0||clip.Length>24)return null;
                foreach(char ch in clip)if("0123456789.,-+".IndexOf(ch)<0)return null;
                return clip;
            }
            if(a!=b&&(Press(Key.C,KeyCode.C)||Press(Key.X,KeyCode.X))){
                GUIUtility.systemCopyBuffer=text.Substring(Math.Min(a,b),Math.Abs(a-b));
                if(k.xKey.wasPressedThisFrame)return "del";
            }
            return null;
        }
        if(Press(Key.Backspace,KeyCode.Backspace))return "back";
        if(Press(Key.Delete,KeyCode.Delete))return "del";
        if(Press(Key.Home,KeyCode.Home))return "home";
        if(Press(Key.End,KeyCode.End))return "end";
        if(Press(Key.LeftArrow,KeyCode.LeftArrow))return "left";
        if(Press(Key.RightArrow,KeyCode.RightArrow))return "right";
        for(int i=0;i<10;i++)if(Press(Digit(i,false),KeyCode.Alpha0+i)||Press(Digit(i,true),KeyCode.Keypad0+i))return i.ToString();
        if(Press(Key.Comma,KeyCode.Comma)||Press(Key.Period,KeyCode.Period)||Press(Key.NumpadPeriod,KeyCode.KeypadPeriod))return ".";
        if(Press(Key.Minus,KeyCode.Minus)||Press(Key.NumpadMinus,KeyCode.KeypadMinus))return "-";
        return null;
    }
}

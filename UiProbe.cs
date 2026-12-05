using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class UiProbe {
 delegate bool Visit(IntPtr h,IntPtr arg);
 [DllImport("user32")]static extern bool EnumWindows(Visit v,IntPtr a);
 [DllImport("user32")]static extern bool EnumChildWindows(IntPtr h,Visit v,IntPtr a);
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int max);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr h,uint m,IntPtr w,StringBuilder s,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32")]public static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 public static IntPtr Window(int pid,string caption){IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr a){int id;GetWindowThreadProcessId(h,out id);var s=new StringBuilder(256);GetWindowText(h,s,256);if(id==pid&&s.ToString()==caption&&IsWindowVisible(h)){found=h;return false;}return true;},IntPtr.Zero);return found;}
 public static string[] Labels(IntPtr h){var items=new List<string>();EnumChildWindows(h,delegate(IntPtr child,IntPtr a){if(IsWindowVisible(child))items.Add(Label(child));return true;},IntPtr.Zero);return items.ToArray();}
 static string Label(IntPtr child){var s=new StringBuilder(1024);IntPtr result;SendMessageTimeout(child,13,(IntPtr)1024,s,2,250,out result);return s.ToString();}
 public static void Click(IntPtr h,string caption){bool found=false;EnumChildWindows(h,delegate(IntPtr c,IntPtr a){if(IsWindowVisible(c)&&Label(c)==caption){PostMessage(c,245,IntPtr.Zero,IntPtr.Zero);found=true;return false;}return true;},IntPtr.Zero);if(!found)throw new Exception("Missing "+caption);}
}

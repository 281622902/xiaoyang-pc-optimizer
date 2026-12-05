using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
namespace DiskKeeper {
[ComImport,Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IOperations {
 void Advise(); void Unadvise(); void SetOperationFlags(uint flags); void SetProgressMessage();void SetProgressDialog();void SetProperties();void SetOwnerWindow();void ApplyPropertiesToItem();void ApplyPropertiesToItems();void RenameItem();void RenameItems();void MoveItem();void MoveItems();void CopyItem();void CopyItems();
 void DeleteItem(IntPtr item,ISink sink);void DeleteItems();void NewItem();void PerformOperations();void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)]out bool aborted);
}
[ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISink {
 void StartOperations();void FinishOperations(int hr);void PreRenameItem(uint flags,IntPtr i,IntPtr name);void PostRenameItem(uint f,IntPtr i,IntPtr n,int hr,IntPtr result);
 void PreMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n);void PostMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result);
 void PreCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n);void PostCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result);
 [PreserveSig]int PreDeleteItem(uint flags,IntPtr i);void PostDeleteItem(uint f,IntPtr i,int hr,IntPtr result);void PreNewItem(uint f,IntPtr d,IntPtr n);void PostNewItem(uint f,IntPtr d,IntPtr n,IntPtr t,uint a,int hr,IntPtr result);
 void UpdateProgress(uint total,uint done);void ResetTimer();void PauseTimer();void ResumeTimer();
}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class Guard:ISink {
 public bool Recycled;public void StartOperations(){}public void FinishOperations(int hr){}public void PreRenameItem(uint f,IntPtr i,IntPtr n){}public void PostRenameItem(uint f,IntPtr i,IntPtr n,int hr,IntPtr result){}
 public void PreMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n){}public void PostMoveItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result){}
 public void PreCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n){}public void PostCopyItem(uint f,IntPtr i,IntPtr d,IntPtr n,int hr,IntPtr result){}
 public int PreDeleteItem(uint flags,IntPtr i){return (flags&0x80)!=0?0:unchecked((int)0x80004004);}
 public void PostDeleteItem(uint f,IntPtr i,int hr,IntPtr result){Recycled=hr>=0&&result!=IntPtr.Zero;}
 public void PreNewItem(uint f,IntPtr d,IntPtr n){}public void PostNewItem(uint f,IntPtr d,IntPtr n,IntPtr t,uint a,int hr,IntPtr result){}
 public void UpdateProgress(uint t,uint d){}public void ResetTimer(){}public void PauseTimer(){}public void ResumeTimer(){}
}
static class Recycle {
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]static extern void SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid iid,out IntPtr item);
 public static void Send(string path){
  if(new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed)throw new IOException("仅在本地固定磁盘使用回收站");
  Exception error=null;Thread thread=new Thread(delegate(){IntPtr item=IntPtr.Zero;IOperations op=null;
   try{var id=new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe");SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out item);
    op=(IOperations)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3ad05575-8857-4850-9277-11b85bdb8e09")));
    var guard=new Guard();op.SetOperationFlags(0x40|0x80000|0x100000|0x400|0x10|4);op.DeleteItem(item,guard);op.PerformOperations();bool aborted;op.GetAnyOperationsAborted(out aborted);if(aborted||!guard.Recycled)throw new IOException("系统未确认回收");}
   catch(Exception ex){error=ex;}finally{if(item!=IntPtr.Zero)Marshal.Release(item);if(op!=null)Marshal.FinalReleaseComObject(op);}
  });thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();if(error!=null)throw error;
 }
}
}


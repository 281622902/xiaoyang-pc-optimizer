using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace DiskKeeper {
partial class Desktop {
 const int NavInk=18, SourceInk=34, RowInk=28, InlineInk=18;
 int IconPixels(int logical){return Math.Max(1,(int)Math.Round(logical*Math.Max(1.0,Font.Height/16.0)));}

 // Center visible pixels instead of stretching the icon's transparent square.
 static Bitmap FitIcon(Bitmap original,int canvas,int ink){
  var visible=Rectangle.Empty;var optical=Rectangle.Empty;
  for(int y=0;y<original.Height;y++)for(int x=0;x<original.Width;x++){
   var color=original.GetPixel(x,y);if(color.A==0)continue;
   var pixel=new Rectangle(x,y,1,1);visible=visible.IsEmpty?pixel:Rectangle.Union(visible,pixel);
   int contrast=255-Math.Min(color.R,Math.Min(color.G,color.B));
   if(color.A*contrast>255*48)optical=optical.IsEmpty?pixel:Rectangle.Union(optical,pixel);
  }
  var output=new Bitmap(canvas,canvas,PixelFormat.Format32bppArgb);if(visible.IsEmpty)return output;
  if(optical.IsEmpty)optical=visible;
  double ratio=Math.Min((double)ink/Math.Max(optical.Width,optical.Height),(double)canvas/Math.Max(visible.Width,visible.Height));
  int w=Math.Max(1,(int)Math.Round(visible.Width*ratio)),h=Math.Max(1,(int)Math.Round(visible.Height*ratio));
  int left=Math.Max(0,Math.Min(canvas-w,(int)Math.Round(canvas/2d-(optical.X-visible.X+optical.Width/2d)*ratio)));
  int top=Math.Max(0,Math.Min(canvas-h,(int)Math.Round(canvas/2d-(optical.Y-visible.Y+optical.Height/2d)*ratio)));
  using(var g=Graphics.FromImage(output))using(var edge=new ImageAttributes()){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   edge.SetWrapMode(WrapMode.TileFlipXY);
   g.DrawImage(original,new Rectangle(left,top,w,h),visible.X,visible.Y,visible.Width,visible.Height,GraphicsUnit.Pixel,edge);
  }
  return output;
 }
 static readonly Dictionary<int,Bitmap> menuSizes=new Dictionary<int,Bitmap>();
 static void PaintMenuGlyph(Graphics graphics,int page,float x,float y,float size,bool selected){
  int side=Math.Max(4,(int)Math.Round(size));int key=side*64+page*2+(selected?1:0);
  Bitmap image;if(!menuSizes.TryGetValue(key,out image)){
   using(var source=new Bitmap(80,80)){
    using(var g=Graphics.FromImage(source))PaintRawMenuGlyph(g,page,4,4,72,selected);
    image=FitIcon(source,side,side);
   }
   menuSizes.Add(key,image);
  }
  graphics.DrawImageUnscaled(image,(int)Math.Round(x),(int)Math.Round(y));
 }
 static Bitmap LocalExecutableIcon(string file){
  if(String.IsNullOrEmpty(file))return null;
  var handles=new IntPtr[1];
  try{if(ExtractIconEx(file,0,handles,null,1)>0&&handles[0]!=IntPtr.Zero)
   using(var icon=Icon.FromHandle(handles[0]))return icon.ToBitmap();
  }catch(ArgumentException){}catch(IOException){}finally{if(handles[0]!=IntPtr.Zero)DestroyIcon(handles[0]);}
  return null;
 }
}
}
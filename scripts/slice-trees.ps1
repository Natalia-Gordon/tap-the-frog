# One-off: slice docs/jump-the-frog/background-trees.jfif into jump_tree_XX.png (transparent).
# Run with Windows PowerShell:  powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\slice-trees.ps1
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
public static class TreeSlicer {
  public static string Run(string src, string outA, string outB) {
    var bmp = new Bitmap(src);
    int w = bmp.Width, h = bmp.Height;
    var data = bmp.LockBits(new Rectangle(0,0,w,h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
    var buf = new byte[Math.Abs(data.Stride) * h];
    System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, buf.Length);
    int stride = data.Stride;
    bmp.UnlockBits(data);
    bool[] fg = new bool[w*h];
    for (int y=0;y<h;y++) for (int x=0;x<w;x++) {
      int i = y*stride + x*4;
      byte b=buf[i], g=buf[i+1], r=buf[i+2];
      int mx = Math.Max(r, Math.Max(g,b)), mn = Math.Min(r, Math.Min(g,b));
      bool white = mn > 232 && (mx-mn) < 22;
      fg[y*w+x] = !white;
    }
    int[] label = new int[w*h];
    var comps = new List<int[]>();
    int id = 0;
    var stack = new Stack<int>();
    for (int y=0;y<h;y++) for (int x=0;x<w;x++) {
      int p = y*w+x;
      if (!fg[p] || label[p]!=0) continue;
      id++;
      int minx=x,miny=y,maxx=x,maxy=y,cnt=0;
      stack.Push(p); label[p]=id;
      while (stack.Count>0) {
        int q = stack.Pop(); cnt++;
        int qx = q % w, qy = q / w;
        if (qx<minx) minx=qx; if (qx>maxx) maxx=qx; if (qy<miny) miny=qy; if (qy>maxy) maxy=qy;
        for (int dy=-2; dy<=2; dy++) for (int dx=-2; dx<=2; dx++) {
          if (dx==0&&dy==0) continue;
          int nx=qx+dx, ny=qy+dy;
          if (nx<0||ny<0||nx>=w||ny>=h) continue;
          int np = ny*w+nx;
          if (fg[np] && label[np]==0) { label[np]=id; stack.Push(np); }
        }
      }
      comps.Add(new int[]{minx,miny,maxx,maxy,cnt,id});
    }
    var keep = new List<int[]>();
    foreach (var c in comps) {
      int cw = c[2]-c[0]+1, ch = c[3]-c[1]+1;
      if (c[4] >= 600 && cw >= 30 && ch >= 30) keep.Add(c);
    }
    keep.Sort(delegate(int[] a, int[] b) {
      int ra = a[1]/120, rb = b[1]/120;
      if (ra!=rb) return ra.CompareTo(rb);
      return a[0].CompareTo(b[0]);
    });
    Directory.CreateDirectory(outA); Directory.CreateDirectory(outB);
    var sb = new System.Text.StringBuilder();
    sb.AppendLine("sheet "+w+"x"+h+" comps="+comps.Count+" kept="+keep.Count);
    int n = 0;
    foreach (var c in keep) {
      int cw = c[2]-c[0]+1, ch = c[3]-c[1]+1;
      var o = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
      for (int y=0;y<ch;y++) for (int x=0;x<cw;x++) {
        int sx=c[0]+x, sy=c[1]+y;
        int sp = sy*w+sx;
        int i = sy*stride + sx*4;
        if (label[sp]==c[5]) {
          byte b=buf[i], g=buf[i+1], r=buf[i+2];
          o.SetPixel(x,y, Color.FromArgb(255,r,g,b));
        } else o.SetPixel(x,y, Color.FromArgb(0,0,0,0));
      }
      string name = "jump_tree_" + n.ToString("00") + ".png";
      o.Save(Path.Combine(outA,name), ImageFormat.Png);
      o.Save(Path.Combine(outB,name), ImageFormat.Png);
      sb.AppendLine(name+" x="+c[0]+" y="+c[1]+" "+cw+"x"+ch+" px="+c[4]);
      o.Dispose(); n++;
    }
    bmp.Dispose();
    return sb.ToString();
  }
}
"@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
$proj = Split-Path -Parent $PSScriptRoot
$src = Join-Path $proj "docs\jump-the-frog\background-trees.jfif"
$a = Join-Path $proj "Assets\StreamingAssets"
$b = Join-Path $proj "Assets\_Project\Resources\Art"
[TreeSlicer]::Run($src, $a, $b)

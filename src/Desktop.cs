using System;
using System.Runtime.InteropServices;

namespace Zhaoxi
{
    internal static class Desktop
    {
        internal const int HotKeyMessage = 0x0312;
        internal const int HotKeyId = 0x5a31;
        private const int StyleIndex = -16;
        private const int Child = 0x40000000;
        private const int Popup = unchecked((int)0x80000000);
        private const uint KeepSize = 1, KeepPosition = 2, KeepOrder = 4, NoActivate = 16, FrameChanged = 32, ShowWindow = 64;
        internal static readonly IntPtr Bottom = new IntPtr(1);
        internal static readonly IntPtr Topmost = new IntPtr(-1);
        internal static readonly IntPtr Normal = new IntPtr(-2);
        [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll",SetLastError=true)] private static extern IntPtr SetParent(IntPtr hwnd, IntPtr parent);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        private const int ExtendedStyle=-20,Layered=0x80000;
        private static readonly UIntPtr AlphaHookId=new UIntPtr(1);
        private delegate IntPtr SubclassProc(IntPtr hwnd,uint message,IntPtr w,IntPtr l,UIntPtr id,UIntPtr data);
        private static readonly SubclassProc AlphaHook=KeepAlphaStyle;
        [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(IntPtr hwnd,SubclassProc proc,UIntPtr id,UIntPtr data);
        [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(IntPtr hwnd,SubclassProc proc,UIntPtr id);
        [DllImport("comctl32.dll")] private static extern IntPtr DefSubclassProc(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hwnd,uint key,byte alpha,uint flags);
        private static IntPtr KeepAlphaStyle(IntPtr hwnd,uint message,IntPtr w,IntPtr l,UIntPtr id,UIntPtr data)
        {
            if(message==0x0082) RemoveWindowSubclass(hwnd,AlphaHook,id); // WM_NCDESTROY
            IntPtr result=DefSubclassProc(hwnd,message,w,l);
            // WPF strips WS_EX_LAYERED from STYLESTRUCT.styleNew for its opaque render target.
            // Preserve just that flag for the compositor's constant window alpha.
            if(message==0x007C && w==new IntPtr(ExtendedStyle))
                Marshal.WriteInt32(l,4,Marshal.ReadInt32(l,4)|Layered);
            return result;
        }
        internal static void SetTransparency(IntPtr hwnd,int percent)
        {
            if(hwnd==IntPtr.Zero)return;
            int style=GetWindowLong(hwnd,ExtendedStyle);
            percent=Math.Max(0,Math.Min(60,percent));
            if(percent==0)
            {
                RemoveWindowSubclass(hwnd,AlphaHook,AlphaHookId);
                if((style&Layered)!=0)SetWindowLong(hwnd,ExtendedStyle,style&~Layered);
                return;
            }
            SetWindowSubclass(hwnd,AlphaHook,AlphaHookId,UIntPtr.Zero);
            if((style&Layered)==0)SetWindowLong(hwnd,ExtendedStyle,style|Layered);
            SetLayeredWindowAttributes(hwnd,0,(byte)Math.Round(255*(100-percent)/100.0),2);
        }
        [DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr hwnd, ref Point point);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr order, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateRoundRectRgn(int x, int y, int right, int bottom, int w, int h);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);

        internal static IntPtr FindDesktop()
        {
            IntPtr prog = FindWindow("Progman", null);
            IntPtr view = prog == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null);
            IntPtr worker = IntPtr.Zero;
            while (view == IntPtr.Zero)
            {
                worker = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null);
                if (worker == IntPtr.Zero) break;
                view = FindWindowEx(worker, IntPtr.Zero, "SHELLDLL_DefView", null);
            }
            return view;
        }

        internal static void Place(IntPtr hwnd, bool floating, int x, int y)
        {
            IntPtr parent = floating ? IntPtr.Zero : FindDesktop();
            int style = GetWindowLong(hwnd, StyleIndex);
            bool wasDesktopChild=(style & Child)!=0;
            if (!floating) SetWindowPos(hwnd, Normal, 0, 0, 0, 0, KeepSize | KeepPosition | NoActivate);
            if (parent != IntPtr.Zero)
            {
                SetWindowLong(hwnd, StyleIndex, (style & ~Popup) | Child);
                SetParent(hwnd, parent);
                if (GetParent(hwnd) != parent) parent = IntPtr.Zero;
            }
            if (parent == IntPtr.Zero && (GetWindowLong(hwnd,StyleIndex) & Child)!=0)
            {
                SetParent(hwnd, IntPtr.Zero);
                SetWindowLong(hwnd, StyleIndex, (style & ~Child) | Popup);
            }
            // Keep the desktop child and the floating window out of the shell switcher.
            const int extendedStyle=-20,toolWindow=0x80,appWindow=0x40000;
            SetWindowLong(hwnd,extendedStyle,(GetWindowLong(hwnd,extendedStyle) | toolWindow) & ~appWindow);
            Point pos = new Point { X=x, Y=y };
            if (parent != IntPtr.Zero) ScreenToClient(parent, ref pos);
            IntPtr order = floating ? Topmost : (parent == IntPtr.Zero ? Bottom : IntPtr.Zero);
            SetWindowPos(hwnd, order, pos.X, pos.Y, 0, 0, KeepSize | FrameChanged | NoActivate | (floating ? ShowWindow : 0));
            if (wasDesktopChild!=(parent!=IntPtr.Zero)) RefreshAfterReparent(hwnd);
        }

        private static void RefreshAfterReparent(IntPtr hwnd)
        {
            // SetParent can leave WPF's old render surface attached. A real WM_SIZE
            // makes it recreate the surface; invalidating the HWND alone does not.
            Rect r;
            if (!GetWindowRect(hwnd,out r)) return;
            int width=r.Right-r.Left,height=r.Bottom-r.Top;
            if (width<=0 || height<=0) return;
            const uint flags=KeepPosition | KeepOrder | NoActivate;
            if (SetWindowPos(hwnd,IntPtr.Zero,0,0,width+1,height,flags))
                SetWindowPos(hwnd,IntPtr.Zero,0,0,width,height,flags);
        }

        internal static void Move(IntPtr hwnd, int x, int y)
        {
            Point p = new Point { X=x, Y=y };
            IntPtr parent = (GetWindowLong(hwnd, StyleIndex) & Child) != 0 ? GetParent(hwnd) : IntPtr.Zero;
            if (parent != IntPtr.Zero) ScreenToClient(parent, ref p);
            SetWindowPos(hwnd, IntPtr.Zero, p.X, p.Y, 0, 0, KeepSize | KeepOrder | NoActivate);
        }

        internal static void Round(IntPtr hwnd)
        {
            Rect r;
            if (!GetWindowRect(hwnd,out r)) return;
            int width = r.Right-r.Left;
            int radius = Math.Max(16, width / 12);
            IntPtr region = CreateRoundRectRgn(0,0,width+1,r.Bottom-r.Top+1,radius,radius);
            if (region != IntPtr.Zero && SetWindowRgn(hwnd,region,true)==0) DeleteObject(region);
        }
    }
}

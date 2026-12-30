using System.Runtime.InteropServices;
unsafe static partial class App
{
    struct Rect { public int x,y,r,b; }
    struct WC {
        public int size,style;
        public delegate* unmanaged<nint,int,nint,nint,nint> proc;
        public int cbCls,cbWin;
        public nint mod,icon,cursor,background;
        public char* menu;
        public char* name;
        public nint small;
    }
    #pragma warning disable CS0649 // WM_DRAWITEM populates this structure.
    struct DrawItem {
        public int type,id,item,action,state;
        public nint window,dc;
        public Rect rect;
        public nint data;
    }
    #pragma warning restore CS0649
    [DllImport("user32")] static extern ushort RegisterClassExW(WC* c);
    [DllImport("user32")] static extern nint CreateWindowExW(int ex,char* cls,char* text,uint style,int x,int y,int w,int h,nint parent,nint menu,nint mod,void* param);
    [DllImport("user32")] static extern nint LoadCursorW(nint h,nint id);
    [DllImport("user32")] static extern nint LoadImageW(nint h,nint id,int type,int x,int y,int flags);
    [DllImport("user32")] static extern nint DefWindowProcW(nint h,int m,nint a,nint b);
    [DllImport("user32")] static extern int GetMessageW(void* msg,nint w,int min,int max);
    [DllImport("user32")] static extern int TranslateMessage(void* msg);
    [DllImport("user32")] static extern nint DispatchMessageW(void* msg);
    [DllImport("user32")] static extern int IsDialogMessageW(nint w,void* msg);
    [DllImport("user32")] static extern int ShowWindow(nint w,int cmd);
    [DllImport("user32")] static extern int IsWindowVisible(nint h);
    [DllImport("user32")] static extern int IsIconic(nint h);
    [DllImport("user32")] static extern int SetForegroundWindow(nint h);
    [DllImport("user32")] static extern int DestroyWindow(nint w);
    [DllImport("user32")] static extern void PostQuitMessage(int code);
    [DllImport("user32")] static extern nint BeginPaint(nint w,void* ps);
    [DllImport("user32")] static extern int EndPaint(nint w,void* ps);
    [DllImport("user32")] static extern int FillRect(nint dc,Rect* r,nint b);
    [DllImport("user32")] static extern int DrawTextW(nint dc,char* text,int len,Rect* r,int format);
    [DllImport("user32")] static extern int DrawFocusRect(nint dc,Rect* r);
    [DllImport("user32")] static extern int InvalidateRect(nint w,Rect* r,int erase);
    [DllImport("user32")] static extern int GetClientRect(nint w,Rect* r);
    [DllImport("user32")] static extern int GetWindowRect(nint w,Rect* r);
    [DllImport("user32")] static extern int SetWindowPos(nint h,nint after,int x,int y,int w,int height,int flags);
    [DllImport("user32")] static extern int AdjustWindowRectExForDpi(Rect* r,uint style,int menu,int ex,int dpi);
    [DllImport("user32")] static extern int GetDpiForSystem();
    [DllImport("user32")] static extern int GetDpiForWindow(nint w);
    [DllImport("user32")] static extern int SystemParametersInfoW(int action,int param,void* value,int flags);
    [DllImport("user32")] static extern nint SendMessageW(nint w,int m,nint a,nint b);
    [DllImport("user32")] static extern int SetWindowTextW(nint w,char* text);
    [DllImport("user32")] static extern int GetWindowTextW(nint w,char* buf,int n);
    [DllImport("user32")] static extern int MessageBoxW(nint w,char* text,char* title,int flags);
    [DllImport("user32")] static extern int EnableWindow(nint w,int on);
    [DllImport("user32")] static extern nint SetFocus(nint w);
    [DllImport("user32")] static extern nint SetTimer(nint w,nint id,int ms,nint proc);
    [DllImport("user32")] static extern nint CreatePopupMenu();
    [DllImport("user32")] static extern int AppendMenuW(nint m,int flags,nint id,char* text);
    [DllImport("user32")] static extern int TrackPopupMenu(nint m,int flags,int x,int y,int r,nint w,void* rect);
    [DllImport("user32")] static extern int DestroyMenu(nint m);
    [DllImport("user32")] static extern int GetCursorPos(int* pt);
    [DllImport("user32")] static extern int RegisterWindowMessageW(char* s);
    [DllImport("user32")] static extern nint FindWindowW(char* cls,char* title);
    [DllImport("kernel32")] static extern nint GetModuleHandleW(char* name);
    [DllImport("kernel32")] static extern nint CreateMutexW(void* sa,int owner,char* name);
    [DllImport("shell32")] static extern int Shell_NotifyIconW(int cmd,void* data);
    [DllImport("gdi32")] static extern nint CreateFontW(int h,int w,int e,int o,int weight,int italic,int underline,int strike,int charset,int output,int clip,int quality,int pitch,char* name);
    [DllImport("gdi32")] static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32")] static extern nint CreateCompatibleBitmap(nint dc,int w,int h);
    [DllImport("gdi32")] static extern int DeleteDC(nint dc);
    [DllImport("gdi32")] static extern int DeleteObject(nint obj);
    [DllImport("gdi32")] static extern nint SelectObject(nint dc,nint obj);
    [DllImport("gdi32")] static extern int SetBkMode(nint dc,int mode);
    [DllImport("gdi32")] static extern int SetTextColor(nint dc,int color);
    [DllImport("gdi32")] static extern int SetBkColor(nint dc,int color);
    [DllImport("gdi32")] static extern nint GetStockObject(int i);
    [DllImport("gdi32")] static extern int SetDCBrushColor(nint dc,int c);
    [DllImport("gdi32")] static extern int RoundRect(nint dc,int x1,int y1,int x2,int y2,int w,int h);
    [DllImport("gdi32")] static extern int BitBlt(nint dst,int x,int y,int w,int h,nint src,int sx,int sy,int op);
    [DllImport("gdi32")] static extern nint CreateRoundRectRgn(int a,int b,int c,int d,int w,int h);
    [DllImport("gdi32")] static extern int SelectClipRgn(nint dc,nint r);
}
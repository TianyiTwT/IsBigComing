using System.Runtime.InteropServices;
unsafe static partial class App
{
    [DllImport("winhttp")] static extern nint WinHttpOpen(char* agent,int access,char* proxy,char* bypass,uint flags);
    [DllImport("winhttp")] static extern nint WinHttpConnect(nint h,char* host,ushort port,uint reserved);
    [DllImport("winhttp")] static extern nint WinHttpOpenRequest(nint h,char* method,char* path,char* version,char* referer,void* accept,uint flags);
    [DllImport("winhttp")] static extern int WinHttpSetTimeouts(nint h,int resolve,int connect,int send,int receive);
    [DllImport("winhttp")] static extern int WinHttpSetOption(nint h,int option,void* data,int len);
    [DllImport("winhttp")] static extern int WinHttpSendRequest(nint h,char* headers,int chars,byte* data,int length,int total,nuint context);
    [DllImport("winhttp")] static extern int WinHttpReceiveResponse(nint h,void* reserved);
    [DllImport("winhttp")] static extern int WinHttpQueryHeaders(nint h,uint info,char* name,void* data,int* len,int* index);
    [DllImport("winhttp")] static extern int WinHttpReadData(nint h,byte* data,int size,int* read);
    [DllImport("winhttp")] static extern int WinHttpCloseHandle(nint h);
    static char* raw,jobKey,error;
    static byte* body;

    static void InitData()
    {
        tok=(Token*)Alloc(MaxTokens*sizeof(Token));
        raw=Buf(MaxBody+1);body=Alloc(MaxBody+1);
        jobKey=Buf(512);error=Buf();
    }
    static int Payload(int id,byte* dest)
    {
        if(id!=1 && id!=2)return 0;
        char* b=stackalloc char[256];
        Cp(b,P("{\"model\":\""));Add(b,Model(id));
        Add(b,P("\",\"messages\":[{\"role\":\"user\",\"content\":\"1\"}],\"thinking\":{\"type\":\"disabled\"},\"max_tokens\":1,\"stream\":false}"));
        return WideCharToMultiByte(65001,0,b,Len(b),dest,256,null,null);
    }
    static bool ReadResponse(nint req,int id)
    {
        int size=4,status=0;
        if(WinHttpQueryHeaders(req,0x20000013,null,&status,&size,null)==0)return false;

        if(status!=200)
        {
            if(status==401||status==403)Cp(error,P("鉴权失败，请检查 API Key"));
            else if(status==429)Cp(error,P("请求限流，请稍后再试"));
            else Num(Cp(error,P("请求失败 · HTTP ")),status);
            return false;
        }
        int used=0,limit=id==0?MaxBody:131072;
        for(;;)
        {
            int got=0;
            if(WinHttpReadData(req,body+used,limit+1-used,&got)==0)return false;
            if(got==0)break;
            used+=got;
            if(used>limit){Cp(error,P("响应超过大小限制"));return false;}
        }
        int n=MultiByteToWideChar(65001,8,body,used,raw,MaxBody);
        raw[n]='\0';
        if(n==0 || Len(raw)!=n || !Parse(raw)){ Cp(error,P("响应格式异常"));return false; }
        return true;
    }
    // Only the worker touches the HTTP handles. Reject redirects before sending
    // the bearer token. Certificate verification stays at the OS defaults.
    static bool Fetch(int id)
    {

        Cp(error,P("无法连接 DeepSeek，请检查网络"));
        if(!Valid(jobKey,510)){Cp(error,P("请检查 API Key"));return false;}
        nint session=WinHttpOpen(P("ProWatchTiny/1.0"),4,null,null,0);
        if(session==0)return false;
        WinHttpSetTimeouts(session,6000,7000,10000,20000);
        nint conn=WinHttpConnect(session,P("api.deepseek.com"),443,0);
        nint req=conn==0?0:WinHttpOpenRequest(conn,P(id==0?"GET":"POST"),
            P(id==0?"/models":"/chat/completions"),null,null,null,0x800000);
        bool ok=false;
        if(req!=0)
        {
            int never=0;
            char* headers=stackalloc char[640];
            Cp(headers,P("Accept: application/json\r\nContent-Type: application/json\r\nAuthorization: Bearer "));
            Add(headers,jobKey,640);Add(headers,P("\r\n"),640);
            byte* data=stackalloc byte[256];
            int n=Payload(id,data);
            if((n!=0||id==0) && WinHttpSetOption(req,88,&never,4)!=0 &&
                WinHttpSendRequest(req,headers,-1,n==0?null:data,n,n,0)!=0 && WinHttpReceiveResponse(req,null)!=0)
                ok=ReadResponse(req,id);
            Clear(headers,640);
            WinHttpCloseHandle(req);
        }
        if(conn!=0)WinHttpCloseHandle(conn);
        WinHttpCloseHandle(session);
        return ok;
    }
}
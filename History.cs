using System.Runtime.InteropServices;
unsafe static partial class App
{
    [DllImport("kernel32")] static extern nint CreateFileW(char* path,uint access,int share,void* security,int mode,int flags,nint template);
    [DllImport("kernel32")] static extern int ReadFile(nint h,byte* data,int n,int* got,void* ov);
    [DllImport("kernel32")] static extern int WriteFile(nint h,byte* data,int n,int* got,void* ov);
    [DllImport("kernel32")] static extern int CreateDirectoryW(char* path,void* security);
    [DllImport("kernel32")] static extern int GetFileSizeEx(nint h,long* size);
    [DllImport("kernel32")] static extern int SetFilePointerEx(nint h,long offset,long* result,int origin);
    static char* historyPath,history;
    static int records;
    static bool diskError;
    static char* Entry(int i)=>history+(i%100)*130;
    static char* Last(int id)
    {
        for(int i=records-1;i>=0 && i>=records-100;i--)
            if(Entry(i)[0]==id)return Entry(i)+1;
        return P("");
    }
    static bool Novel(int id,char* value)
    {
        bool known=false;
        for(int i=records-1;i>=0 && i>=records-100;i--)
        {
            char* p=Entry(i); if(p[0]!=id)continue;
            if(Same(p+1,value))return false;
            known=true;
        }
        return known;
    }
    static void Remember(int id,char* value)
    {
        char* p=Entry(records++);*p=(char)id;Cp(p+1,value,129);
    }
    static void LoadHistory()
    {
        historyPath=Buf(1024);
        uint n=GetEnvironmentVariableW(P("LOCALAPPDATA"),historyPath,1024);
        if(n==0||n>950){*historyPath='\0';diskError=true;return;}
        Add(historyPath,P("\\ProWatchTiny\\fingerprints.tsv"),1024);
        nint h=CreateFileW(historyPath,0x80000000,3,null,3,128,0);
        if(h==-1){uint err=GetLastError();diskError=err!=2&&err!=3;return;}
        long length=0;
        int used=0;
        bool ok=GetFileSizeEx(h,&length)!=0 && (length<=65536||SetFilePointerEx(h,-65536,null,2)!=0)
            && ReadFile(h,body,65536,&used,null)!=0;
        CloseHandle(h);
        if(!ok){diskError=true;return;}
        int k=MultiByteToWideChar(65001,8,body,used,raw,MaxBody);
        raw[k]='\0';
        char* line=raw;
        for(char* p=raw;p<raw+k;p++)
        {
            if(*p!='\n')continue;
            *p='\0';
            char* m=line;
            while(*m!=0 && *m!='\t')m++;
            if(*m!=0)
            {
                char* v=++m;
                while(*v!=0 && *v!='\t')v++;
                if(*v!=0)
                {
                    *v++='\0';
                    int id=Is(m,Flash)?1:Is(m,Old)?2:0;
                    if(id!=0 && Valid(v,128))Remember(id,v);
                }
            }
            line=p+1;
        }
    }
    static void Save(int id,char* value)
    {
        if(Same(Last(id),value))return;
        Remember(id,value);
        if(historyPath==null || *historyPath==0)return;
        char* dir=stackalloc char[1024];Cp(dir,historyPath,1024);
        int i=Len(dir);while(i>0 && dir[i]!='\\')i--;
        dir[i]='\0';CreateDirectoryW(dir,null);
        nint h=CreateFileW(historyPath,4,1,null,4,128,0);
        if(h==-1){diskError=true;return;}
        char* row=stackalloc char[256];Clock(row,true);
        Add(row,P("\t"));Add(row,Model(id));Add(row,P("\t"));Add(row,value);Add(row,P("\n"));
        byte* data=stackalloc byte[256];int written=0;
        int n=WideCharToMultiByte(65001,0,row,Len(row),data,256,null,null);
        diskError=n==0||WriteFile(h,data,n,&written,null)==0||written!=n;
        CloseHandle(h);
    }
}
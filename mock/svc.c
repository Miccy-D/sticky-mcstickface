// Mock of Kingston's login window. With linger.flag it stays running, hidden, after a login, like the real one: same control numbers. Password "Bob411" creates unlocked.flag; submissions are counted.
#include <windows.h>
#include <stdio.h>
static HWND box; static char dir[MAX_PATH];
static void note(const char*n,const char*m){char p[MAX_PATH];sprintf(p,"%s\\%s",dir,n);FILE*f=fopen(p,"a");fputs(m,f);fclose(f);}
LRESULT CALLBACK P(HWND h,UINT m,WPARAM w,LPARAM l){
  if(m==WM_COMMAND&&LOWORD(w)==2048){char t[200];GetWindowTextA(box,t,200);note("submits.txt","x");
    if(!strcmp(t,"Bob411")){note("unlocked.flag","1");char f[MAX_PATH];sprintf(f,"%s\\linger.flag",dir);if(GetFileAttributesA(f)!=INVALID_FILE_ATTRIBUTES)ShowWindow(h,SW_HIDE);else DestroyWindow(h);}
    else MessageBoxA(h,"Invalid password. 9 Attempts left before your DT5000 is blocked permanently.","DT5000",0);return 0;}
  if(m==WM_DESTROY){PostQuitMessage(0);return 0;} return DefWindowProcA(h,m,w,l);}
int WINAPI WinMain(HINSTANCE i,HINSTANCE p,LPSTR c,int s){
  strcpy(dir,c); char me[MAX_PATH];GetModuleFileNameA(0,me,MAX_PATH);for(char*q=me;*q;q++)if(*q=='\\'||*q==':')*q='_';CreateMutexA(0,0,me);if(GetLastError()==ERROR_ALREADY_EXISTS)return 0;
  char g[MAX_PATH];sprintf(g,"%s\\stall.flag",dir);FILE*z=fopen(g,"r+");if(z){int n=fgetc(z)-'0';if(n>0){rewind(z);fputc('0'+n-1,z);fclose(z);Sleep(INFINITE);}fclose(z);} // starts but never shows a window, that many times
  sprintf(g,"%s\\slow.flag",dir);if(GetFileAttributesA(g)!=INVALID_FILE_ATTRIBUTES)Sleep(5000);
  WNDCLASSA k={0};k.lpfnWndProc=P;k.hInstance=i;k.lpszClassName="mock";RegisterClassA(&k);
  char f[MAX_PATH];sprintf(f,"%s\\setup.flag",dir);BOOL setup=GetFileAttributesA(f)!=INVALID_FILE_ATTRIBUTES;
  HWND h=CreateWindowA("mock",setup?"Device Initialization - DT5000":"Login device - DT5000",WS_OVERLAPPEDWINDOW|WS_VISIBLE,50,50,400,200,0,0,i,0);
  if(setup)CreateWindowA("BUTTON","Next>",WS_CHILD|WS_VISIBLE,10,60,80,25,h,(HMENU)2018,i,0);
  else{box=CreateWindowA("EDIT","",WS_CHILD|WS_VISIBLE|ES_PASSWORD,10,10,200,25,h,(HMENU)2002,i,0);
  CreateWindowA("BUTTON","Login",WS_CHILD|WS_VISIBLE,10,60,80,25,h,(HMENU)2048,i,0);}
  MSG m;while(GetMessageA(&m,0,0,0)>0){TranslateMessage(&m);DispatchMessageA(&m);}return 0;}

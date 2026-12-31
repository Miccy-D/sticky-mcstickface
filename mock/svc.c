// Mock of Kingston's login window. With linger.flag it stays running, hidden, after a login, like the real one: same control numbers. Password "Bob411" creates unlocked.flag; submissions are counted.
#include <windows.h>
#include <stdio.h>
static HWND box; static char dir[MAX_PATH];
static void note(const char*n,const char*m){char p[MAX_PATH];sprintf(p,"%s\\%s",dir,n);FILE*f=fopen(p,"a");fputs(m,f);fclose(f);}
// Kingston's setup pages, as separate windows with the real control numbers. setup.flag says how it should behave:
//   ok, login (asks for a login at the end), popup (a message after the password), odd (an unknown third page), extra (an unexpected box on the password page),
//   closes (goes away after the licence), dead (Next never works after the password), format (shows a format window instead), stays (never finishes). What was typed goes in setup.txt.
static HINSTANCE in; static char how[20]; static int page; static HWND cur;
static HWND add(HWND h,const char*k,const char*t,int id,DWORD st,int y){return CreateWindowA(k,t,WS_CHILD|WS_VISIBLE|st,10+(id==2018?200:0),y,150,22,h,(HMENU)(INT_PTR)id,in,0);}
LRESULT CALLBACK P(HWND h,UINT m,WPARAM w,LPARAM l);
static void loginWindow(void){HWND h=CreateWindowA("mock","Login device - DT5000",WS_OVERLAPPEDWINDOW|WS_VISIBLE,50,50,400,200,0,0,in,0);box=add(h,"EDIT","",2002,ES_PASSWORD,10);add(h,"BUTTON","Login",2048,0,60);}
static void show(int n){
  HWND old=cur;page=n;HWND h=cur=CreateWindowA("setup","Device Initialization - DT5000",WS_OVERLAPPEDWINDOW|WS_VISIBLE,60,60,440,320,0,0,in,0);
  if(n==1){HWND c=add(h,"COMBOBOX","",2019,CBS_DROPDOWNLIST,40);SendMessageA(c,CB_ADDSTRING,0,(LPARAM)"English");SendMessageA(c,CB_SETCURSEL,0,0);}
  if(n==2){add(h,"BUTTON","Accept",2043,BS_AUTORADIOBUTTON|WS_GROUP,40);add(h,"BUTTON","Decline",2044,BS_AUTORADIOBUTTON,70);add(h,"EDIT","licence",2040,ES_READONLY|WS_GROUP,100);}
  if(n==3){add(h,"EDIT","",2011,ES_PASSWORD,40);add(h,"EDIT","",2007,ES_PASSWORD,70);add(h,"EDIT","",2008,0,100);if(!strcmp(how,"extra"))add(h,"EDIT","",2222,0,130);}
  if(n==4){if(!strcmp(how,"odd"))add(h,"STATIC","Please choose a colour",1,0,40);else{add(h,"EDIT","",2034,0,40);add(h,"EDIT","",2030,0,70);add(h,"EDIT","",2102,ES_MULTILINE,100);}}
  if(n==5){add(h,"STATIC","WARNING: Formatting will erase ALL data on this disk.",1,0,40);add(h,"EDIT","",2002,ES_PASSWORD,70);add(h,"BUTTON","OK",2051,0,200);}
  add(h,"BUTTON","Next>",2018,n==2?WS_DISABLED:0,200);add(h,"BUTTON","Cancel",4017,0,230); if(old)DestroyWindow(old);}
static void item(int id,char*t){t[0]=0;GetDlgItemTextA(cur,id,t,200);}
LRESULT CALLBACK S(HWND h,UINT m,WPARAM w,LPARAM l){int id=LOWORD(w);
  if(m==WM_TIMER){KillTimer(h,1);if(!strcmp(how,"login")){loginWindow();DestroyWindow(h);}else{note("unlocked.flag","1");DestroyWindow(h);}return 0;}
  if(m==WM_COMMAND&&page==2&&(id==2043||id==2044))EnableWindow(GetDlgItem(h,2018),IsDlgButtonChecked(h,2043));
  if(m==WM_COMMAND&&id==4017)ExitProcess(0);
  if(m==WM_COMMAND&&id==2018){char a[200],b[200],c[200];
    if(page==1){note("setup.txt","language;");show(!strcmp(how,"format")?5:2);}
    else if(page==2){note("setup.txt","licence;");if(!strcmp(how,"closes"))ExitProcess(0);show(3);}
    else if(page==3){item(2011,a);item(2007,b);item(2008,c);note("setup.txt",!strcmp(a,b)&&*c&&!strcmp(a,"Bob411")?"password:":"BAD:");note("setup.txt",c);note("setup.txt",";");
      if(!strcmp(how,"popup")){MessageBoxA(h,"The Hint is too similar to the password.","DT5000",0);return 0;} if(!strcmp(how,"dead"))return 0; show(4);}
    else if(page==4){item(2034,a);item(2030,b);item(2102,c);note("setup.txt",*a||*b||*c?"CONTACT;":"blank;");EnableWindow(GetDlgItem(h,2018),0);if(strcmp(how,"stays"))SetTimer(h,1,2500,0);}
    else note("setup.txt","FORMAT;");
    return 0;}
  return DefWindowProcA(h,m,w,l);}
LRESULT CALLBACK P(HWND h,UINT m,WPARAM w,LPARAM l){
  if(m==WM_COMMAND&&LOWORD(w)==2048){char t[200];GetWindowTextA(box,t,200);note("submits.txt","x");
    if(!strcmp(t,"Bob411")){note("unlocked.flag","1");char f[MAX_PATH];sprintf(f,"%s\\linger.flag",dir);if(GetFileAttributesA(f)!=INVALID_FILE_ATTRIBUTES)ShowWindow(h,SW_HIDE);else DestroyWindow(h);}
    else MessageBoxA(h,"Invalid password. 9 Attempts left before your DT5000 is blocked permanently.","DT5000",0);return 0;}
  if(m==WM_DESTROY){PostQuitMessage(0);return 0;} return DefWindowProcA(h,m,w,l);}
int WINAPI WinMain(HINSTANCE i,HINSTANCE p,LPSTR c,int s){
  strcpy(dir,c); char me[MAX_PATH];GetModuleFileNameA(0,me,MAX_PATH);for(char*q=me;*q;q++)if(*q=='\\'||*q==':')*q='_';CreateMutexA(0,0,me);if(GetLastError()==ERROR_ALREADY_EXISTS)return 0;
  char g[MAX_PATH];sprintf(g,"%s\\stall.flag",dir);FILE*z=fopen(g,"r+");if(z){int n=fgetc(z)-'0';if(n>0){rewind(z);fputc('0'+n-1,z);fclose(z);Sleep(INFINITE);}fclose(z);} // starts but never shows a window, that many times
  sprintf(g,"%s\\slow.flag",dir);if(GetFileAttributesA(g)!=INVALID_FILE_ATTRIBUTES)Sleep(5000);
  WNDCLASSA k={0};k.lpfnWndProc=P;k.hInstance=i;k.lpszClassName="mock";RegisterClassA(&k);in=i;k.lpfnWndProc=S;k.lpszClassName="setup";RegisterClassA(&k);
  char f[MAX_PATH];sprintf(f,"%s\\setup.flag",dir);BOOL setup=GetFileAttributesA(f)!=INVALID_FILE_ATTRIBUTES;
  if(setup){FILE*q=fopen(f,"r");if(!fgets(how,20,q))strcpy(how,"ok");fclose(q);show(1);}else loginWindow();
  MSG m;while(GetMessageA(&m,0,0,0)>0){TranslateMessage(&m);DispatchMessageA(&m);}return 0;}

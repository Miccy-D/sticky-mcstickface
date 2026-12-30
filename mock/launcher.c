#include <windows.h>
#include <stdio.h>
int WINAPI WinMain(HINSTANCE i,HINSTANCE p,LPSTR c,int s){char d[MAX_PATH],x[2*MAX_PATH+50];GetModuleFileNameA(0,d,MAX_PATH);*strrchr(d,'\\')=0;
 sprintf(x,"\"%s\\temp\\s1\\DT5000Svc.exe\" %s",d,d);STARTUPINFOA a={sizeof a};PROCESS_INFORMATION q;return !CreateProcessA(0,x,0,0,0,0,0,0,&a,&q);}

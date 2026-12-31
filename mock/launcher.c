// Mock of Kingston's launcher. It starts the helper from a temporary folder named after the stick's serial number (serial.txt, or s1).
// With stay.flag it behaves like the real one: it stays until its helper ends, and a second one started from the same path gives up at once.
// MOCK_HOME moves the helper and the flags off the drive the launcher is on, so that drive can be unplugged.
#include <windows.h>
#include <stdio.h>
int WINAPI WinMain(HINSTANCE i,HINSTANCE p,LPSTR c,int s){char d[MAX_PATH],o[MAX_PATH],n[60]="s1",f[MAX_PATH+20],x[3*MAX_PATH];GetModuleFileNameA(0,d,MAX_PATH);*strrchr(d,'\\')=0;
 sprintf(f,"%s\\serial.txt",d);FILE*q=fopen(f,"r");if(q){if(fgets(n,60,q))n[strcspn(n,"\r\n ")]=0;fclose(q);}
 if(!GetEnvironmentVariableA("MOCK_HOME",o,MAX_PATH))strcpy(o,d);
 sprintf(f,"%s\\stay.flag",o);BOOL stay=GetFileAttributesA(f)!=INVALID_FILE_ATTRIBUTES;
 if(stay){char m[MAX_PATH];strcpy(m,d);for(char*k=m;*k;k++)if(*k=='\\'||*k==':')*k='_';CreateMutexA(0,0,m);if(GetLastError()==ERROR_ALREADY_EXISTS)return 0;SetCurrentDirectoryA("C:\\");}
 sprintf(x,"\"%s\\temp\\%s\\DT5000Svc.exe\" %s",o,n,o);STARTUPINFOA a={sizeof a};PROCESS_INFORMATION r;if(!CreateProcessA(0,x,0,0,0,0,0,stay?"C:\\":0,&a,&r))return 1;
 if(stay)WaitForSingleObject(r.hProcess,INFINITE);return 0;}

/* POSIX mock of the subset of AsTCP used by Server.c. Not the vendor runtime. */
#include "VhnTcpServerVar.h"
#include <arpa/inet.h>
#include <errno.h>
#include <fcntl.h>
#include <signal.h>
#include <stdio.h>
#include <string.h>
#include <sys/socket.h>
#include <unistd.h>
#include <time.h>

BOOL RunRequest, ListenerValid, ClientValid;
char BindAddress[16], ActiveAddress[16], PeerAddress[16];
VhnTcpState State, LastErrorState;
UDINT ListenerId, ClientId, EchoLength, RetryScans, CloseScans;
UDINT ConnectionCount, ReceivedBytes, SentBytes;
UINT LastStatus;
USINT EchoBuffer[512];
TcpOpen_typ OpenFb;
TcpServer_typ AcceptFb;
TcpRecv_typ RecvFb;
TcpSend_typ SendFb;
TcpClose_typ CloseFb;
extern void ProgramInit(void);
extern void ProgramCyclic(void);

#define MOCK_ERROR 40001u
static int nonblocking(int fd)
{
    return fcntl(fd,F_SETFL,fcntl(fd,F_GETFL,0)|O_NONBLOCK);
}
void TcpOpen(TcpOpen_typ *f)
{
    int fd, one=1;
    struct sockaddr_in a;
    if (!f->enable) { f->status=0; return; }
    memset(&a,0,sizeof(a)); a.sin_family=AF_INET; a.sin_port=htons(f->port);
    if (inet_pton(AF_INET,(char*)f->pIfAddr,&a.sin_addr)!=1) { f->status=MOCK_ERROR; return; }
    fd=socket(AF_INET,SOCK_STREAM,0);
    if (fd<0) { f->status=MOCK_ERROR; return; }
    setsockopt(fd,SOL_SOCKET,SO_REUSEADDR,&one,sizeof(one));
    if (nonblocking(fd)<0 || bind(fd,(struct sockaddr*)&a,sizeof(a))<0) {
        close(fd); f->status=MOCK_ERROR; return;
    }
    f->ident=fd; f->status=0;
}
void TcpServer(TcpServer_typ *f)
{
    struct sockaddr_in a; socklen_t n=sizeof(a); int fd;
    if (!f->enable) { f->status=0; return; }
    if (listen((int)f->ident,f->backlog)<0) { f->status=MOCK_ERROR; return; }
    fd=accept((int)f->ident,(struct sockaddr*)&a,&n);
    if (fd<0) { f->status=(errno==EAGAIN||errno==EWOULDBLOCK)?ERR_FUB_BUSY:MOCK_ERROR; return; }
    if (nonblocking(fd)<0) { close(fd); f->status=MOCK_ERROR; return; }
    inet_ntop(AF_INET,&a.sin_addr,(char*)f->pIpAddr,16);
    f->identclnt=fd; f->status=0;
}
void TcpRecv(TcpRecv_typ *f)
{
    ssize_t n;
    if (!f->enable) { f->status=0; return; }
    n=recv((int)f->ident,(void*)f->pData,f->datamax,0);
    f->recvlen=0;
    if(n==0) f->status=tcpERR_NOT_CONNECTED;
    else if(n<0) f->status=(errno==EAGAIN||errno==EWOULDBLOCK)?tcpERR_NO_DATA:tcpERR_NOT_CONNECTED;
    else { f->recvlen=(UDINT)n; f->status=0; }
}
void TcpSend(TcpSend_typ *f)
{
    ssize_t n;
    if (!f->enable) { f->status=0; return; }
    n=send((int)f->ident,(void*)f->pData,f->datalen,MSG_NOSIGNAL);
    if(n<0 && (errno==EAGAIN||errno==EWOULDBLOCK)) f->status=ERR_FUB_BUSY;
    else f->status=(n>=0 && (UDINT)n==f->datalen)?0:MOCK_ERROR;
}
void TcpClose(TcpClose_typ *f)
{
    if(!f->enable) { f->status=0; return; }
    f->status=close((int)f->ident)==0?0:MOCK_ERROR;
}
static volatile sig_atomic_t stopping=0;
static void stop(int sig) { (void)sig; stopping=1; }
int main(void)
{
    struct timespec delay={0,1000000};
    int i;
    ProgramInit();
    if (State!=VHN_OFF || RunRequest) return 2;
    RunRequest=1;
    for(i=0;i<10;i++) ProgramCyclic();
    if(State!=VHN_OFF) return 3; /* Empty bind address must not open. */
    strcpy(BindAddress,"127.0.0.1");
    signal(SIGTERM,stop); signal(SIGINT,stop);
    while(!stopping) {
        ProgramCyclic();
        if(State==VHN_FAULT) return 4;
        nanosleep(&delay,NULL);
    }
    RunRequest=0;
    for(i=0;i<1000 && State!=VHN_OFF && State!=VHN_FAULT;i++) {
        ProgramCyclic(); nanosleep(&delay,NULL);
    }
    printf("connections=%lu rx=%lu tx=%lu listener=%d client=%d state=%d\n",
      (unsigned long)ConnectionCount,(unsigned long)ReceivedBytes,(unsigned long)SentBytes,
      ListenerValid,ClientValid,State);
    return State==VHN_OFF && !ListenerValid && !ClientValid?0:5;
}

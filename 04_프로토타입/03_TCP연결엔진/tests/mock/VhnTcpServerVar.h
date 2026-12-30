#ifndef MOCK_SERVERVAR_H
#define MOCK_SERVERVAR_H
#include "VhnTcpServerTyp.h"
#include <AsTCP.h>
extern BOOL RunRequest, ListenerValid, ClientValid;
extern char BindAddress[16], ActiveAddress[16], PeerAddress[16];
extern VhnTcpState State, LastErrorState;
extern UDINT ListenerId, ClientId, EchoLength, RetryScans, CloseScans;
extern UDINT ConnectionCount, ReceivedBytes, SentBytes;
extern UINT LastStatus;
extern USINT EchoBuffer[512];
extern TcpOpen_typ OpenFb;
extern TcpServer_typ AcceptFb;
extern TcpRecv_typ RecvFb;
extern TcpSend_typ SendFb;
extern TcpClose_typ CloseFb;
#endif

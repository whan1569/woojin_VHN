#ifndef MOCK_ASTCP_H
#define MOCK_ASTCP_H
#include <bur/plctypes.h>
/* Model status symbols, not a substitute for B&R's SDK. */
#define ERR_FUB_BUSY 65535u
#define tcpERR_NO_DATA 32605u
#define tcpERR_NOT_CONNECTED 32609u
typedef struct { BOOL enable; UDINT pIfAddr; UINT port,options,status; UDINT ident; } TcpOpen_typ;
typedef struct { BOOL enable; UDINT ident,pIpAddr; UINT backlog,status; UDINT identclnt; } TcpServer_typ;
typedef struct { BOOL enable; UDINT ident,pData,datamax,recvlen; UINT flags,status; } TcpRecv_typ;
typedef struct { BOOL enable; UDINT ident,pData,datalen; UINT flags,status; } TcpSend_typ;
typedef struct { BOOL enable; UDINT ident; UINT how,status; } TcpClose_typ;
void TcpOpen(TcpOpen_typ *);
void TcpServer(TcpServer_typ *);
void TcpRecv(TcpRecv_typ *);
void TcpSend(TcpSend_typ *);
void TcpClose(TcpClose_typ *);
#endif

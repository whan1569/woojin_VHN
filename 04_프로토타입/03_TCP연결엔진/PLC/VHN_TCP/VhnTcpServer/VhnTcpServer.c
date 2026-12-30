#include <bur/plc.h>
#include <bur/plctypes.h>
#include <AsTCP.h>
#include <string.h>
#include "VhnTcpServerTyp.h"
#include "VhnTcpServerVar.h"
#include "Config.h"

#ifdef _DEFAULT_INCLUDES
#include <AsDefault.h>
#endif

/* Only numeric, non-wildcard IPv4 bind addresses are accepted.
   No process variable, protocol parser or physical output is referenced. */
static BOOL validAddress(void)
{
    unsigned int i, part, digits, dots;
    char c;
    part = digits = dots = 0u;
    for (i = 0u; i < sizeof(BindAddress); ++i) {
        c = BindAddress[i];
        if (c >= '0' && c <= '9') {
            if (digits == 1u && part == 0u) return 0; /* No octal-like notation. */
            if (++digits > 3u) return 0;
            part = part * 10u + (unsigned int)(c - '0');
            if (part > 255u) return 0;
        } else if (c == '.' || c == '\0') {
            if (digits == 0u) return 0;
            if (c == '\0') {
                return dots == 3u && strcmp(BindAddress, "0.0.0.0") != 0
                    && strcmp(BindAddress, "255.255.255.255") != 0;
            }
            if (dots == 0u && (part == 0u || part >= 224u)) return 0;
            if (++dots > 3u) return 0;
            part = digits = 0u;
        } else return 0;
    }
    return 0;
}

static void resetOpen(void)   { OpenFb.enable = 0; TcpOpen(&OpenFb); }
static void resetAccept(void) { AcceptFb.enable = 0; TcpServer(&AcceptFb); }
static void resetRecv(void)   { RecvFb.enable = 0; TcpRecv(&RecvFb); }
static void resetSend(void)   { SendFb.enable = 0; TcpSend(&SendFb); }
static void resetClose(void)  { CloseFb.enable = 0; TcpClose(&CloseFb); }

static void rememberError(UINT status)
{
    LastStatus = status;
    LastErrorState = State;
}

/* Close both sockets after a session, then reopen if still enabled.
   On an ambiguous close failure, retain the identifiers and latch FAULT. */
static void beginCleanup(void)
{
    CloseScans = 0;
    EchoLength = 0;
    if (ClientValid) State = VHN_CLOSE_CLIENT;
    else if (ListenerValid) State = VHN_CLOSE_LISTENER;
    else {
        RetryScans = 0;
        State = RunRequest ? VHN_RETRY : VHN_OFF;
    }
}

static void stopActive(void)
{
    switch (State) {
    case VHN_OPEN: resetOpen(); break;
    case VHN_ACCEPT: resetAccept(); break;
    case VHN_RECEIVE: resetRecv(); break;
    case VHN_SEND: resetSend(); break;
    default: break;
    }
    beginCleanup();
}

void _INIT ProgramInit(void)
{
    RunRequest = 0;
    State = VHN_OFF;
    ListenerId = ClientId = 0;
    ListenerValid = ClientValid = 0;
    EchoLength = RetryScans = CloseScans = 0;
    ConnectionCount = ReceivedBytes = SentBytes = 0;
    LastStatus = 0;
    LastErrorState = VHN_OFF;
    memset(BindAddress, 0, sizeof(BindAddress));
    memset(ActiveAddress, 0, sizeof(ActiveAddress));
    memset(PeerAddress, 0, sizeof(PeerAddress));
    resetOpen();
    resetAccept();
    resetRecv();
    resetSend();
    resetClose();
}

void _CYCLIC ProgramCyclic(void)
{
    UINT status;

    /* A stop is a test-server stop, never a machine stop. */
    if (!RunRequest && (State == VHN_OPEN || State == VHN_ACCEPT ||
                        State == VHN_RECEIVE || State == VHN_SEND)) {
        stopActive();
        return;
    }

    switch (State) {
    case VHN_OFF:
        if (RunRequest && validAddress()) {
            memcpy(ActiveAddress, BindAddress, sizeof(ActiveAddress));
            LastStatus = 0;
            LastErrorState = VHN_OFF;
            State = VHN_OPEN;
        }
        break;

    case VHN_OPEN:
        OpenFb.enable = 1;
        OpenFb.pIfAddr = (UDINT)ActiveAddress;
        OpenFb.port = VHN_TCP_PORT;
        OpenFb.options = 0;
        TcpOpen(&OpenFb);
        status = OpenFb.status;
        if (status == ERR_FUB_BUSY) break;
        if (status == 0) {
            ListenerId = OpenFb.ident;
            ListenerValid = 1;
            resetOpen();
            State = VHN_ACCEPT;
        } else {
            rememberError(status);
            resetOpen();
            beginCleanup();
        }
        break;

    case VHN_ACCEPT:
        AcceptFb.enable = 1;
        AcceptFb.ident = ListenerId;
        AcceptFb.backlog = VHN_TCP_BACKLOG;
        AcceptFb.pIpAddr = (UDINT)PeerAddress;
        TcpServer(&AcceptFb);
        status = AcceptFb.status;
        if (status == ERR_FUB_BUSY) break;
        if (status == 0) {
            ClientId = AcceptFb.identclnt;
            ClientValid = 1;
            ++ConnectionCount;
            resetAccept();
            State = VHN_RECEIVE;
        } else {
            rememberError(status);
            resetAccept();
            beginCleanup();
        }
        break;

    case VHN_RECEIVE:
        RecvFb.enable = 1;
        RecvFb.ident = ClientId;
        RecvFb.pData = (UDINT)EchoBuffer;
        RecvFb.datamax = sizeof(EchoBuffer);
        RecvFb.flags = 0;
        TcpRecv(&RecvFb);
        status = RecvFb.status;
        if (status == ERR_FUB_BUSY) break;
        if (status == tcpERR_NO_DATA) {
            resetRecv();
            break;
        }
        if (status == 0 && RecvFb.recvlen > 0 &&
            RecvFb.recvlen <= sizeof(EchoBuffer)) {
            EchoLength = RecvFb.recvlen;
            ReceivedBytes += EchoLength;
            resetRecv();
            State = VHN_SEND;
        } else {
            if (status != 0) rememberError(status);
            resetRecv();
            beginCleanup();
        }
        break;

    case VHN_SEND:
        /* The buffer and length remain unchanged while the FB is busy. */
        SendFb.enable = 1;
        SendFb.ident = ClientId;
        SendFb.pData = (UDINT)EchoBuffer;
        SendFb.datalen = EchoLength;
        SendFb.flags = 0;
        TcpSend(&SendFb);
        status = SendFb.status;
        if (status == ERR_FUB_BUSY) break;
        if (status == 0) {
            SentBytes += EchoLength;
            EchoLength = 0;
            resetSend();
            State = VHN_RECEIVE;
        } else {
            /* Do not blindly resend on partial/ambiguous send errors. */
            rememberError(status);
            resetSend();
            beginCleanup();
        }
        break;

    case VHN_CLOSE_CLIENT:
    case VHN_CLOSE_LISTENER:
        CloseFb.enable = 1;
        CloseFb.ident = (State == VHN_CLOSE_CLIENT) ? ClientId : ListenerId;
        CloseFb.how = 0;
        TcpClose(&CloseFb);
        status = CloseFb.status;
        if (status == ERR_FUB_BUSY) {
            if (++CloseScans >= VHN_TCP_CLOSE_MAX_SCANS) {
                rememberError(status);
                /* Do not reopen or discard a possibly live socket. */
                State = VHN_FAULT;
            }
            break;
        }
        if (status != 0) {
            rememberError(status);
            resetClose();
            State = VHN_FAULT;
            break;
        }
        resetClose();
        CloseScans = 0;
        if (State == VHN_CLOSE_CLIENT) {
            ClientValid = 0;
            ClientId = 0;
        } else {
            ListenerValid = 0;
            ListenerId = 0;
        }
        beginCleanup();
        break;

    case VHN_RETRY:
        if (!RunRequest) State = VHN_OFF;
        else if (++RetryScans >= VHN_TCP_RETRY_SCANS)
            State = VHN_OFF;
        break;

    case VHN_FAULT:
        /* No automatic reopen; inspect LastStatus/LastErrorState and
           socket state in AS. Recover only in the isolated test setup. */
        break;

    default:
        State = VHN_FAULT;
        break;
    }
}

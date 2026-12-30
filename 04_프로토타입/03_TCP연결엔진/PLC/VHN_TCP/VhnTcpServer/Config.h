#ifndef VHN_TCP_CONFIG_H
#define VHN_TCP_CONFIG_H

/* Isolated bench test only; verify that this port is unused on the target. */
#define VHN_TCP_PORT             15020u
#define VHN_TCP_BACKLOG          1u
#define VHN_TCP_RETRY_SCANS      100u
#define VHN_TCP_CLOSE_MAX_SCANS  500u

/* The buffer length is sizeof(EchoBuffer), declared in Server.var.
   BindAddress is set in the Watch window while the server is disabled. */
#endif

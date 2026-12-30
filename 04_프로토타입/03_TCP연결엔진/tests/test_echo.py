"""Build original cyclic code against POSIX mock and test real loopback TCP only."""
import pathlib
import socket
import subprocess
import tempfile
import time

root = pathlib.Path(__file__).resolve().parents[1]
port = 15020

def connect():
    until = time.monotonic() + 5
    while True:
        try:
            return socket.create_connection(("127.0.0.1", port), timeout=1)
        except OSError:
            if time.monotonic() > until:
                raise
            time.sleep(0.02)

def exact(sock, n):
    chunks = bytearray()
    while len(chunks) < n:
        part = sock.recv(n - len(chunks))
        if not part:
            raise AssertionError("early EOF")
        chunks.extend(part)
    return bytes(chunks)

with tempfile.TemporaryDirectory() as tmp:
    exe = pathlib.Path(tmp) / "mock_echo"
    subprocess.run(["gcc", "-std=c99", "-D_POSIX_C_SOURCE=200809L", "-Wall", "-Wextra", "-Werror",
                    "-I", str(root / "tests/mock"),
                    str(root / "PLC/VHN_TCP/VhnTcpServer/VhnTcpServer.c"),
                    str(root / "tests/mock_runtime.c"), "-o", str(exe)], check=True)
    print("[BUILD] PASS (host mock; not AS)")
    # Refuse to send test payloads to a pre-existing listener.
    with socket.socket() as guard:
        guard.bind(("127.0.0.1", port))
    proc = subprocess.Popen([str(exe)], stdout=subprocess.PIPE, text=True)
    try:
        with connect() as sock:
            for payload in (b"HELLO", b"VHN_TEST", bytes(range(256))*5):
                sock.sendall(payload)
                assert exact(sock, len(payload)) == payload
        print("[ECHO] PASS repeated and >512-byte binary stream")
        time.sleep(0.3)  # Close/reopen takes scan-based backoff.
        with connect() as sock:
            sock.sendall(b"RECONNECT")
            assert exact(sock, 9) == b"RECONNECT"
        print("[RECONNECT] PASS")
    finally:
        proc.terminate()
        out, _ = proc.communicate(timeout=5)
        print(out.strip())
        assert proc.returncode == 0
    assert "listener=0 client=0 state=0" in out
    print("[STOP] PASS")
    print("[LIMIT] POSIX mock only; vendor FB and actual PLC not tested.")

"""Resilient localhost TCP client for newline-delimited gesture JSON."""
from __future__ import annotations
import json, socket, time
from dataclasses import asdict, dataclass

@dataclass(slots=True)
class GestureMessage:
    gesture: str = "idle"
    x: float = 0.5
    y: float = 0.5
    dx: float = 0.0
    dy: float = 0.0
    zoom: float = 0.0
    active: bool = False
    confidence: float = 0.0
    timestamp: float = 0.0
    walk: float = 0.0
    steer_x: float = 0.5
    has_steering: bool = False
    turn: float = 0.0
    has_turn: bool = False

class GestureTcpClient:
    def __init__(self, host: str = "127.0.0.1", port: int = 5055) -> None:
        if host not in ("127.0.0.1", "localhost"): raise ValueError("localhost only")
        self.host, self.port, self._socket, self._next_attempt = host, port, None, 0.0
        self._last_error_log = 0.0
    @property
    def connected(self) -> bool: return self._socket is not None
    def _connect(self) -> bool:
        now = time.monotonic()
        if now < self._next_attempt: return False
        self._next_attempt = now + 1.0
        try:
            self._socket = socket.create_connection((self.host, self.port), timeout=0.08)
            self._socket.settimeout(0.08)
            print(f"[TCP] Connected to Unity at {self.host}:{self.port}", flush=True)
            return True
        except OSError as error:
            if now - self._last_error_log >= 2.0:
                print(f"[TCP] Waiting for Unity at {self.host}:{self.port}: {error}", flush=True)
                self._last_error_log = now
            return False
    def send(self, message: GestureMessage) -> bool:
        if self._socket is None and not self._connect(): return False
        message.timestamp = time.time()
        try:
            self._socket.sendall((json.dumps(asdict(message), separators=(",", ":")) + "\n").encode())
            return True
        except OSError as error:
            print(f"[TCP] Send failed: {error}; reconnecting", flush=True)
            self.close(); return False
    def close(self) -> None:
        if self._socket:
            try: self._socket.close()
            except OSError as error: print(f"[TCP] Close warning: {error}", flush=True)
            print("[TCP] Disconnected from Unity", flush=True)
        self._socket = None

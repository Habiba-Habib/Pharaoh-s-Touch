"""Keyboard-driven Unity gesture test client; no webcam required."""
from __future__ import annotations
import argparse, time
from .tcp_client import GestureMessage, GestureTcpClient

def main() -> int:
    parser = argparse.ArgumentParser(); parser.add_argument("--port", type=int, default=5055)
    client = GestureTcpClient(port=parser.parse_args().port)
    print("p=select centre, w=walk straight, wl/wr=open-palm steer left/right, s=walk backward, a/d=artifact point movement or rotate, +/-=zoom, n/b=next/previous, u=audio, f=fist close, x=stop, q=quit")
    if client.send(GestureMessage()):
        print("[READY] Connected to Unity. Type p and press Enter.")
    else:
        print("[NOT CONNECTED] Unity must be in Play mode. You may start Play mode, then type p.")
    try:
        while True:
            key = input("> ").strip().lower()
            if key == "q": return 0
            if key == "p":
                connected = False
                for _ in range(20):
                    if client.send(GestureMessage("point", .5, .5, active=True, confidence=1)):
                        connected = True
                        break
                    time.sleep(.25)
                if not connected:
                    print("[FAILED] Unity is not listening on port 5055. Enter Unity Play mode first.")
                    continue
                # Hold a centre-point target long enough for Unity's stability filter,
                # then pinch to select the highlighted exhibit.
                for _ in range(6):
                    client.send(GestureMessage("point", .5, .5, active=True, confidence=1))
                    time.sleep(.05)
                print("[P SENT] Check Unity: the central mask should now be selected." if client.send(GestureMessage("pinch", .5, .5, active=True, confidence=1)) else "[FAILED] Unity disconnected before pinch.")
                time.sleep(.08); client.send(GestureMessage())
                continue
            if key == "w":
                # Send a stable palm for longer than Unity's 0.32 s walking
                # activation time. A final idle packet deliberately stops it.
                print("[WALK] Holding a stable open palm for 1.2 seconds...")
                for _ in range(24):
                    if not client.send(GestureMessage("open_palm", .5, .5, dx=0, active=True, confidence=1)):
                        print("Unity is not connected")
                        break
                    time.sleep(.05)
                client.send(GestureMessage())
                print("[STOP] Idle sent; the avatar should decelerate and stop.")
                continue
            if key in ("wl", "wr"):
                palm_x = .25 if key == "wl" else .75
                print(f"[PALM STEER] Walking and turning {'left' if key == 'wl' else 'right'}...")
                for _ in range(24):
                    if not client.send(GestureMessage("open_palm", palm_x, .5, dx=0, active=True, confidence=1)):
                        print("Unity is not connected")
                        break
                    time.sleep(.05)
                client.send(GestureMessage())
                continue
            if key == "s":
                print("[BACKWARD] Holding two fingers steady for 1.2 seconds...")
                for _ in range(24):
                    if not client.send(GestureMessage("two_fingers", .5, .5, dx=0, dy=0, active=True, confidence=1)):
                        print("Unity is not connected")
                        break
                    time.sleep(.05)
                client.send(GestureMessage())
                print("[STOP] Idle sent; the avatar should decelerate and stop.")
                continue
            if key == "x":
                print("[STOP] Idle sent." if client.send(GestureMessage()) else "Unity is not connected")
                continue
            messages = {
                "a": GestureMessage("point", dx=-.08, active=True, confidence=1),
                "d": GestureMessage("point", dx=.08, active=True, confidence=1),
                "+": GestureMessage("two_fingers", dy=-.08, active=True, confidence=1),
                "-": GestureMessage("two_fingers", dy=.08, active=True, confidence=1),
                "n": GestureMessage("open_palm", dx=.12, active=True, confidence=1),
                "b": GestureMessage("open_palm", dx=-.12, active=True, confidence=1),
                "u": GestureMessage("thumbs_up", active=True, confidence=1),
                "f": GestureMessage("closed_fist", active=True, confidence=1),
            }
            if key not in messages: print("Unknown command"); continue
            print("sent" if client.send(messages[key]) else "Unity is not connected")
            time.sleep(.08); client.send(GestureMessage())
    finally: client.close()

if __name__ == "__main__": raise SystemExit(main())

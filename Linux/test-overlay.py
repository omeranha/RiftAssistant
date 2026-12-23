"""Run a synthetic presenter test inside a private Xvfb server (python-xlib)."""

import mmap
import os
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import time

from Xlib import X, Xatom, display
from Xlib.ext import shape


def wait_for(predicate):
    for _ in range(150):
        if result := predicate():
            return result
        time.sleep(0.01)
    raise AssertionError("Timed out waiting for " + str(predicate))


def test(presenter, directory):
    d = display.Display()
    root = d.screen().root
    active = d.intern_atom("_NET_ACTIVE_WINDOW")
    window = root.create_window(137, 83, 320, 180, 0, X.CopyFromParent)
    window.set_wm_name("Test client")
    window.map()
    root.change_property(active, Xatom.WINDOW, 32, [window.id])
    d.sync()
    path = Path(directory) / "frames"
    path.touch(mode=0o600)
    process = subprocess.Popen([presenter, path, "Test client"], stdout=subprocess.PIPE)
    try:
        assert process.stdout.readline() == b"ready\n"
        overlay = next(w for w in root.query_tree().children
                       if w.get_wm_name() == "RiftAssistant Linux")
        assert not overlay.shape_get_rectangles(shape.SK.Input).rectangles
        with path.open("r+b") as f, mmap.mmap(f.fileno(), 0) as frame:
            assert frame[:4] == b"RAT1"

            def send(width, height):
                struct.pack_into("<III", frame, 8, 1, width, height)
                frame[64:72] = bytes.fromhex("00000000 00102080")
                struct.pack_into("<I", frame, 4, 1)
                wait_for(lambda: frame[4] == 0)

            def shown():
                return overlay.get_attributes().map_state == X.IsViewable

            send(320, 180)
            wait_for(shown)
            g = overlay.get_geometry()
            assert (g.x, g.y, g.width, g.height, g.depth) == (137, 83, 320, 180, 32)
            assert overlay.get_image(0, 0, 2, 1, X.ZPixmap, 0xffffffff).data == frame[64:72]
            window.configure(x=41, y=57, width=200)
            d.sync()
            time.sleep(.1)
            send(200, 180)
            g = overlay.get_geometry()
            assert (g.x, g.y, g.width) == (41, 57, 200)
            frame[8] = 0
            wait_for(lambda: not shown())
            send(200, 180)
            wait_for(shown)
            root.change_property(active, Xatom.WINDOW, 32, [0])
            d.sync()
            wait_for(lambda: not shown())
            send(200, 180)
            assert not shown()
            root.change_property(active, Xatom.WINDOW, 32, [window.id])
            d.sync()
            time.sleep(.1)
            send(200, 180)
            wait_for(shown)
            wait_for(lambda: not shown())  # Stale frames disappear.
    finally:
        process.terminate()
        process.wait(timeout=3)
        d.close()


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit("Usage: python3 Linux/test-overlay.py PATH_TO_RIFT_PRESENT")
    if os.environ.get("RIFT_TEST_DISPLAY") != "private":
        os.environ["RIFT_TEST_DISPLAY"] = "private"
        os.execvp("xvfb-run", ["xvfb-run", "-a", sys.executable, *sys.argv])
    with tempfile.TemporaryDirectory(dir="/dev/shm") as directory:
        test(sys.argv[1], directory)
    print("X11 presenter checks passed")

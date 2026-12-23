# Experimental Linux overlay

RiftAssistant runs in the same Proton prefix as Diablo III. A small Linux program displays the Direct2D output in a transparent, click-through X11 window. This addresses setups where the Windows overlay starts and draws frames but stays invisible under Wine.

RiftAssistant reads game memory. Using it may put your game account at risk.

## Requirements

- A Linux x86-64 desktop with a local composited X11 or XWayland display. The game must use X11 or XWayland too. The presenter needs a 32-bit ARGB visual, SHAPE input regions, MIT-SHM with file descriptor support and a window manager that sets `_NET_ACTIVE_WINDOW`.
- A working Diablo III installation launched with UMU and Proton, including Direct3D 11 support. The prefix needs its usual `Z:\` mapping to the host filesystem.
- Bash, `flock`, a private `XDG_RUNTIME_DIR` and 64 MiB free in `/dev/shm`.
- For the build, install the .NET 10 SDK, a C compiler, `pkg-config` and development files for `xcb`, `xcb-shm` and `xcb-shape`.

## Build and run

From the repository root, build a directory containing the launcher, presenter and self-contained Windows application.

```bash
./Linux/build.sh
```

To choose a different output directory, pass an absolute path as the first argument. Run the launcher from the build output.

Start Diablo III first. Use the same prefix, Proton installation and UMU settings as your game launcher. Replace the example paths with your own.

```bash
export WINEPREFIX="/path/to/existing/prefix"  # contains drive_c
export PROTONPATH="/path/to/Proton"           # contains proton
./bin/linux-x64/riftassistant
```

If your launcher bundles UMU, set `UMU_RUN` to the full path of its `umu-run` executable. If the launcher sets `GAMEID`, supply the same value. The script starts RiftAssistant with `PROTON_VERB=runinprefix` and `PROTON_ENABLE_WAYLAND=0`. It allows one instance per user.

Return focus to the game. The terminal should report `Visible` with the game dimensions and position. Verify that clicks reach the game, the overlay follows the game window and switching away hides it. Use F9 to toggle visibility and Ctrl+End to exit with the default hotkeys.

## Troubleshooting and limits

- If the presenter reports `Ready` but never reports `Visible`, check the game prefix and the exact X11 `WM_NAME` of the focused game window. The default is `Diablo III`. For another title, set both `RIFT_WINDOW_TITLE` in the environment and `DiabloWindowTitle` in the application settings.
- If startup fails with access denied in `Process.MainModule` while installing keyboard or mouse hooks, see [the separate input fix](https://github.com/omeranha/RiftAssistant/pull/1).
- Native Wayland windows are unsupported. Fractional scaling, multiple monitors and compositor stacking can affect placement or visibility.
- Copying frames back from the GPU costs bandwidth. Lower `OverlayFps` if needed. A value of zero uses a 60 FPS timer on this path. One frame must fit in 64 MiB including the 64-byte header. 3840 × 2160 fits.

## Test without Diablo III

After building, install Python 3.8 or newer with `python-xlib`, `xvfb-run`, Xvfb and `xauth`. Run the following from the repository root.

```bash
python3 Linux/test-overlay.py ./bin/linux-x64/rift-present
```

The test creates a private Xvfb display and checks pixel values, window geometry, the empty input region, focus changes and hiding stale frames. Test compositor transparency and hotkeys separately in a real desktop session.

## Frame handoff

The launcher creates a private file in `/dev/shm` and passes its Wine path in `RIFT_LINUX_FRAMES`. With this variable unset the application uses the existing Windows swap chain.

The first five little-endian 32-bit words are the `RAT1` signature, ready flag, visibility flag, width and height. Tightly packed premultiplied BGRA pixels start at byte 64. The producer skips busy frames. The presenter clears the ready flag after X has copied the pixels or after discarding a hidden frame. It hides the window if frames stop for more than 750 ms.

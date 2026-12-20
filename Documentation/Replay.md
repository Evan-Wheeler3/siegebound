# Render a trace

Build the Release harness first. On Linux with Python 3, Pillow, DejaVu Sans Bold and FFmpeg installed, run from the project root.

    dotnet Tools/bin/Release/net8.0/Bench.dll trace | python3 Tools/replay.py | ffmpeg -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 25 -i - -c:v libx264 -pix_fmt yuv420p -movflags faststart replay.mp4

The capture uses 2,500 troops and two scripted shots at (85, 97), launched at frames 48 and 158. Ground types and per-frame wall health are read directly from the binary trace. Positions, deaths, shot paths and counts come from Battle. Python draws its own diagnostic sprites and impact particles.

The new trace stores a 97 × 97 float height field after the ground bytes. Use Python with NumPy and SciPy for optional spacing diagnostics.

    dotnet Tools/bin/Release/net8.0/Bench.dll trace > /tmp/field.bin
    python3 Tools/spacing.py /tmp/field.bin

For the older trace from f83b3b5, pass --legacy to skip reading the height field.

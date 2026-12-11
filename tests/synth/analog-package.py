"""Writes a copy of the synthetic core's package renamed "Synth Analog", declaring
four analog controls (two stick axes, a trigger and a mouse axis) and the
axesProperty setting that makes the core name what it was given as its "Axes"
property, for the analog witness leg (issue 731).

Usage: analog-package.py <src package> <out package>
"""
import json
import os
import sys
import zipfile

src, out = sys.argv[1:3]
if not os.path.exists(src):
    open(out, "wb").close()
    sys.exit(0)
with zipfile.ZipFile(src) as zi, zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as zo:
    for info in zi.infolist():
        data = zi.read(info.filename)
        if info.filename == "waterbox.config":
            cfg = json.loads(data)
            cfg["coreName"] = "Synth Analog"
            cfg["input"]["axes"] = [
                {"name": "P1 Stick X", "min": -128, "max": 127, "neutral": 0, "header": "SX"},
                {"name": "P1 Stick Y", "min": -128, "max": 127, "neutral": 0, "header": "SY"},
                {"name": "P1 Trigger", "min": 0, "max": 255, "neutral": 0, "header": "Tr"},
                {"name": "P1 Mouse X", "min": -1000, "max": 1000, "neutral": 0, "header": "MX"},
            ]
            cfg["settings"] = cfg.get("settings", []) + [
                {"name": "axesProperty", "display": "setting.initfillbyte",
                 "description": "setting.initfillbyte.about", "type": "int",
                 "min": 0, "max": 1, "default": 1, "sync": True}
            ]
            data = (json.dumps(cfg, indent=2) + "\n").encode()
        zo.writestr(info, data)

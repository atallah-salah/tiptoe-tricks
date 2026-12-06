#!/bin/bash
# Headless WebGL build with the Unity 2022.3.62f3 installed on this box (same as stealth-top/build.sh)
cd /workspace/tiptoe-tricks
xvfb-run -a /home/box/Unity/Hub/Editor/2022.3.62f3/Editor/Unity -batchmode -nographics -projectPath /workspace/tiptoe-tricks -executeMethod TipBuild.BuildWebGL -logFile /tmp/tip-build.log > /dev/null 2>&1
R=$?; cp docs/thumb.jpg Build/WebGL/thumb.jpg 2>/dev/null; echo EXIT $R
grep -E "error CS|TIPTOE BUILD RESULT" /tmp/tip-build.log | sort -u | head -30

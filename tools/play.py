"""Playtest harness: runs the level checker, then the autoplay bot on every level; prints RESULT lines and console errors.
usage: python3 tools/play.py URL OUTDIR [levels e.g. 1,2,3] [speed]"""
import sys, os, re, time
from playwright.sync_api import sync_playwright
url, out = sys.argv[1], sys.argv[2]; levels = [int(x) for x in (sys.argv[3] if len(sys.argv) > 3 else '1,2,3,4,5,6,7,8,9,10').split(',')]
speed = sys.argv[4] if len(sys.argv) > 4 else '8'
os.makedirs(out, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/opt/google/chrome/chrome", headless=True, args=["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader", "--autoplay-policy=no-user-gesture-required"])
    pg = b.new_context(viewport={"width": 1280, "height": 600}).new_page()
    logs = []; pg.on("console", lambda m: logs.append(m.type + ": " + m.text)); pg.on("pageerror", lambda e: logs.append("PAGEERROR " + str(e)))
    pg.goto(url, timeout=180000); pg.wait_for_function("window.unityInstance!==undefined", timeout=180000); pg.wait_for_timeout(2000)
    S = lambda c: pg.evaluate(f"unityInstance.SendMessage('Game','Cmd','{c}')")
    S('check'); pg.wait_for_timeout(1500)
    for l in logs:
        if 'CHECK' in l: print(l)
    for n in levels:
        mark = len(logs); S(f'level {n}'); S('bot 1'); S(f'speed {speed}'); t0 = time.time(); res = None; shot = False
        while time.time() - t0 < 400:
            pg.wait_for_timeout(500)
            for l in logs[mark:]:
                if f'RESULT level={n} ' in l: res = l
            if not shot and time.time() - t0 > 12: pg.screenshot(path=f'{out}/L{n:02d}_mid.png'); shot = True
            if res: break
        print(res or f'L{n} NO RESULT (timeout)', flush=True); pg.wait_for_timeout(1300); pg.screenshot(path=f'{out}/L{n:02d}_end.png')
        S('speed 1')
    if os.environ.get('BOTLOG'):
        for l in logs:
            if 'BOT ' in l or 'RESULT' in l: print(l[:200])
    open(f'{out}/console.txt','w').write('\n'.join(logs))
    errs = [l for l in logs if ("rror" in l or "xception" in l) and "GL_" not in l]
    print("ERRORS:", len(errs)); print("\n".join(e[:1500] for e in errs[:6]))
    b.close()

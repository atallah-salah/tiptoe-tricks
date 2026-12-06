# Deterministic frame-stepped capture: world advanced 1/30 s per frame via the 'adv' hook (speed 0).
import sys, os
from playwright.sync_api import sync_playwright
url, out = sys.argv[1], sys.argv[2]; os.makedirs(out, exist_ok=True)
script = [s.strip() for s in sys.argv[3].split(';') if s.strip()]
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/opt/google/chrome/chrome", headless=True, args=["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader"])
    ctx = b.new_context(viewport={"width": 844, "height": 390}, device_scale_factor=2, is_mobile=True, has_touch=True)
    pg = ctx.new_page(); logs = []; pg.on("console", lambda m: logs.append(m.text))
    pg.goto(url, timeout=180000); pg.wait_for_function("window.unityInstance!==undefined", timeout=120000); pg.wait_for_timeout(2000)
    n = 0
    def cmd(c): pg.evaluate(f"unityInstance.SendMessage('Game','Cmd','{c}')")
    for s in script:
        k, _, v = s.partition(' ')
        if k == 'wait': pg.wait_for_timeout(int(v))
        elif k == 'shot': pg.screenshot(path=f"{out}/{v}.png")
        elif k == 'frames':
            cnt, _, name = v.partition(' ')
            for i in range(int(cnt)):
                cmd("adv 0.033333"); pg.wait_for_timeout(60); pg.screenshot(path=f"{out}/{name}{i:03d}.png")
        else: cmd(s)
    print("ok", [l for l in logs if "xception" in l][:3]); b.close()

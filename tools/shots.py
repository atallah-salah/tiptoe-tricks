"""Marketing/report screenshots: python3 tools/shots.py URL OUTDIR"""
import sys, os
from playwright.sync_api import sync_playwright
url, out = sys.argv[1], sys.argv[2]; os.makedirs(out, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/opt/google/chrome/chrome", headless=True, args=["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader"])
    pg = b.new_context(viewport={"width": 1280, "height": 600}).new_page()
    logs=[]; pg.on("console", lambda m: logs.append(m.type+": "+m.text))
    def boot(u):
        pg.goto(u, timeout=180000); pg.wait_for_function("window.unityInstance!==undefined", timeout=180000); pg.wait_for_timeout(3000)
    S = lambda c: pg.evaluate(f"unityInstance.SendMessage('Game','Cmd','{c}')")
    shot = lambda n, w=1200: (pg.wait_for_timeout(w), pg.screenshot(path=f"{out}/{n}.png"))
    boot(url); shot("01_menu"); S("levels"); shot("02_levels_locked")
    boot(url + "?unlock=1"); S("levels"); shot("03_levels_unlocked")
    S("intro 7"); shot("04_intro")
    S("level 7"); S("go"); S("bot 1"); S("speed 3"); pg.wait_for_timeout(9000); S("speed 1"); shot("05_play_l7", 500)
    S("pause"); shot("06_pause"); S("pause")
    S("level 9"); S("go"); S("bot 1"); S("speed 3"); pg.wait_for_timeout(8000); S("speed 1"); shot("07_night_l9", 500)
    S("level 10"); S("go"); S("bot 1"); S("speed 3"); pg.wait_for_timeout(14000); S("speed 1"); shot("08_play_l10", 500)
    S("level 4"); S("go"); S("result"); shot("09_results", 2500)
    print("errors", [l for l in logs if "xception" in l or "rror" in l])
    b.close()

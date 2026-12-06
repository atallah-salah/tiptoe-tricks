import sys, os
from playwright.sync_api import sync_playwright
url, out = sys.argv[1], sys.argv[2]; levels = [int(x) for x in sys.argv[3].split(',')]; grid = len(sys.argv) > 4 and sys.argv[4] == 'grid'
os.makedirs(out, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/opt/google/chrome/chrome", headless=True, args=["--use-gl=angle", "--use-angle=swiftshader", "--enable-unsafe-swiftshader"])
    pg = b.new_context(viewport={"width": 1600, "height": 900}).new_page()
    pg.goto(url, timeout=180000); pg.wait_for_function("window.unityInstance!==undefined", timeout=180000); pg.wait_for_timeout(1500)
    for n in levels:
        pg.evaluate(f"unityInstance.SendMessage('Game','Cmd','view {n}')")
        if grid: pg.evaluate("unityInstance.SendMessage('Game','Cmd','grid')")
        pg.wait_for_timeout(1200); pg.screenshot(path=f'{out}/view{n:02d}.png'); print('shot', n)
    b.close()

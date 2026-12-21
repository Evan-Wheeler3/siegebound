"""Run from the project root with Playwright installed. This uses a fresh browser profile."""
import os
import base64
import struct
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from playwright.sync_api import sync_playwright

os.chdir("docs")
with sync_playwright() as runner:
    engine = getattr(runner, os.getenv("ENGINE", "chromium"))
    browser = engine.launch(executable_path=os.getenv("BROWSER_PATH"))
    page = browser.new_page(viewport={"width": 844, "height": 390}, is_mobile=True, has_touch=True)
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))
    with ThreadingHTTPServer(("127.0.0.1", 0), SimpleHTTPRequestHandler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        page.goto(f"http://127.0.0.1:{server.server_port}/")
        page.locator("#begin").wait_for()
        page.wait_for_function("!!navigator.serviceWorker.controller")
        assert page.locator("#tool3").is_disabled()
        page.locator("#barracks").tap()
        page.locator("#tool3").tap()
        assert page.locator("#cash").text_content() == "1,250"
        assert page.locator("#tool6").count() == 0
        assert page.locator("#friends").text_content() == "36"
        page.locator("#menu").tap()
        page.get_by_text("Undo order", exact=True).tap()
        assert page.locator("#friends").text_content() == "26"
        page.locator("#menu").tap()
        page.get_by_text("Undo order", exact=True).tap()
        page.locator("#tool1").tap()
        page.mouse.move(392, 156)
        page.mouse.down()
        page.mouse.move(462, 164, steps=4)
        page.mouse.up()
        gold = page.locator("#cash").text_content()
        assert gold == "1,325", gold
        page.locator("#tool4").tap()
        assert page.locator("#friends").text_content() == "27"
        gold = page.locator("#cash").text_content()
        assert gold == "1,290"
        page.locator("#barracks").tap()
        gold = page.locator("#cash").text_content()
        server.shutdown()

    page.reload()
    page.locator("#begin").wait_for()
    assert page.locator("#cash").text_content() == gold
    assert page.locator("#friends").text_content() == "27"
    page.locator("#begin").tap()
    page.locator("#pause").tap()
    page.locator("#send3").tap()
    assert page.locator("#friends").text_content() == "37"
    assert "15s" in page.locator("#send3").text_content()
    page.locator("#aim").tap()
    page.touchscreen.tap(361, 106)
    page.locator("#fire").tap()
    assert "Reload" in page.locator("#fire").text_content()
    # Continue an existing run at the former forge and roster limits.
    data = struct.pack("<10i", 0x53494745, 3, 65, 10000, 4, 0, 120, -1, -1, 0x53494745)
    page.evaluate("s=>localStorage.setItem('siegebound.river.v1',s)", base64.b64encode(data).decode())
    page.reload()
    page.locator("#barracks").tap()
    page.locator("#tool3").tap()
    page.locator("#tool7").tap()
    assert page.locator("#friends").text_content() == "130"
    assert "525" in page.locator("#tool7").text_content()
    page.reload()
    page.locator("#begin").wait_for()
    assert page.locator("#friends").text_content() == "130"
    assert "525" in page.locator("#tool7").text_content()
    assert not errors, errors
    browser.close()
    print("Recruitment, undo, construction, offline restore, wave and shot passed.")

"""Check the same static UI as the embedded browser. The mocked bridge has no account access."""
from pathlib import Path
from playwright.sync_api import sync_playwright
root=Path(__file__).resolve().parents[1]
out=root/'work/entry034'
out.mkdir(parents=True,exist_ok=True)
with sync_playwright() as p:
 browser=p.chromium.launch(channel='chrome')
 page=browser.new_page()
 issues=[]
 page.on('pageerror',lambda exc:issues.append(str(exc)))
 page.goto((root/'Boarding/index.html').as_uri())
 page.evaluate("""connect({initial:cb=>cb('{"owner":false,"profile":null}'),generate:cb=>cb("ExampleOnly_123456789"),submit:(mode,user,pw,remember,cb)=>cb("Check your username and password.")})""")
 page.evaluate('document.fonts.ready')
 page.wait_for_timeout(2500)
 for w,h in [(1440,900),(390,844),(1100,660)]:
  page.set_viewport_size({'width':w,'height':h})
  for theme in ['dark','light']:
   if page.evaluate('root.dataset.theme')!=theme:
    page.click('#theme');page.wait_for_timeout(2480)
   for action in ['login','register','keeper']:
    page.evaluate('mode=>select(mode,false)',action)
    page.wait_for_timeout(310)
    assert page.evaluate('document.documentElement.scrollWidth===window.innerWidth')
    assert page.evaluate("""[...document.images].some(x=>x.classList.contains('up')&&x.naturalWidth===1280)""")
    assert page.evaluate("document.querySelector('#go').getBoundingClientRect().right<=window.innerWidth")
    page.screenshot(path=str(out/f'{w}-{theme}-{action}.png'))
 page.evaluate("select('login',false)")
 page.click("#register");page.click("#generate")
 assert page.input_value("#password")=='ExampleOnly_123456789'
 page.click('#show');assert page.locator('#password').get_attribute('type')=='password'
 page.fill('#user','Tester');page.click('#go');assert 'Check' in page.inner_text('#error')
 page.click('#fx');assert page.evaluate("root.dataset.fx==='low'")
 assert not issues,issues
 browser.close()
 print('PASS 18 layouts, no overflow, theme, reduced effects, registration, password visibility, errors')

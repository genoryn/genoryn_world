"""Full browser-to-TLS integration using a temporary operator and temporary database."""
from online import prepare,Gateway,Path,tempfile,asyncio,relay
import secrets,ipaddress
from control import Bridge,LOCAL
from playwright.async_api import async_playwright
from session import encode

async def suite():
    with tempfile.TemporaryDirectory() as tmp:
        root=Path(tmp)
        endpoint=prepare(root)
        gateway=Gateway(root/'db',root)
        for name in ('SkyWatcher','Passenger_01','Northline','CloudWalker','RailGuest','Observer'):
            gateway.accounts.enter('register',name,secrets.token_urlsafe(18))
        gateway.accounts.block_player('Observer',True)
        gateway.room.blocked['observer']='Observer'
        async with await asyncio.start_server(gateway.accept,'127.0.0.1',47319,limit=2048,ssl=gateway.context):
            bridge=Bridge(endpoint=endpoint)
            url=await bridge.start()
            try:
                async with async_playwright() as pw:
                    browser=await pw.chromium.launch(channel='chrome',headless=True)
                    page=await browser.new_page(viewport={'width':1450,'height':1060})
                    await page.goto(url)
                    await page.wait_for_function("document.getElementById('mode').textContent==='ONLINE ROOM'")
                    spoof=await page.request.post(bridge.origin+'/call',data={'action':'state'})
                    assert spoof.status==403
                    bad=await bridge.call({'action':'state','token':'noauth'})
                    assert bad['kind']=='denied'
                    gateway.console.ip=ipaddress.ip_address('192.0.2.1')
                    assert (await bridge.call({'action':'login','password':'unit-test-passphrase','otp':'unit-otp'}))['kind']=='denied'
                    gateway.console.ip=LOCAL
                    await page.screenshot(path='work/control-login.png')
                    await page.fill('#pass','unit-test-passphrase')
                    await page.fill('#otp','unit-otp')
                    await page.click('#auth button')
                    await page.wait_for_selector('.person',timeout=4500)
                    assert (await bridge.call({'action':'login','password':'unit-test-passphrase','otp':'unit-otp'}))['kind']=='denied'
                    async def click(who,what,answer=None):
                        row=page.locator('.person, .action').filter(has_text=who)
                        await row.get_by_role('button',name=what,exact=True).click(timeout=2800)
                        if answer:await page.fill('#answer',answer)
                        await page.click('#confirm button.solid')
                        await page.wait_for_timeout(270)
                    await click('Passenger_01','Block')
                    assert 'passenger_01' in gateway.room.blocked
                    await click('Passenger_01','Unblock')
                    assert 'passenger_01' not in gateway.room.blocked
                    await click('Northline','Rename','Nightline')
                    await click('Registration','On')
                    assert not gateway.console.flags['registration']
                    try:await relay.authenticate(endpoint,'a'*64,dict(name='ClosedReg',password=secrets.token_urlsafe(19),mode='register'))
                    except ValueError:pass
                    else:raise AssertionError('closed registration')
                    await click('Registration','Off')
                    reader,writer=await relay.authenticate(endpoint,'a'*64,dict(name='Meridian_09',password=secrets.token_urlsafe(19),mode='register'))
                    writer.write(encode(dict(kind='join',code='',ticket='',revision=34)))
                    assert b'welcome' in await reader.readline()
                    await page.evaluate('refresh()')
                    await page.wait_for_timeout(360)
                    await page.click('#new')
                    await page.fill('#subject','Marketing team briefing')
                    from datetime import datetime,timedelta,timezone
                    start=(datetime.now(timezone.utc)+timedelta(days=1)).replace(hour=15,minute=0,second=0,microsecond=0)
                    await page.fill('#when',start.strftime('%Y-%m-%dT%H:%M'))
                    await page.locator('.person').filter(has_text='Meridian_09').get_by_text('Invite',exact=True).click()
                    await page.click('#composer .solid')
                    await page.click('#confirm button.solid')
                    await page.wait_for_selector('#calendar .action',timeout=3500)
                    import json
                    packet=json.loads(await asyncio.wait_for(reader.readline(),2))
                    assert packet['kind']=='agenda' and '11:00 UTC' in packet['detail'] and 'Marketing' in packet['detail']
                    assert packet['names'][0]==str(int(start.timestamp())-4*3600)
                    await page.evaluate("document.getElementById('toast').textContent=''")
                    await page.screenshot(path='work/control-panel.png',full_page=True)
                    await page.click('#calendar button')
                    await page.click('#confirm button.solid')
                    assert b'Cancelled' in await asyncio.wait_for(reader.readline(),2)
                    await page.wait_for_timeout(270)
                    await page.click('#new')
                    await page.fill('#subject','Meridian public briefing')
                    await page.fill('#when',start.strftime('%Y-%m-%dT%H:%M'))
                    await page.select_option('#scope','website')
                    await page.click('#composer .solid')
                    await page.fill('#answer','invalid')
                    await page.click('#confirm button.solid')
                    assert not gateway.console.meetings.rows
                    await page.fill('#answer','website')
                    await page.click('#confirm button.solid')
                    assert b'PUBLIC' in await asyncio.wait_for(reader.readline(),2)
                    await page.wait_for_timeout(300)
                    await click('Meridian_09','Disconnect')
                    assert not gateway.room.clients
                    assert b'removed' in await reader.readline()
                    writer.close()
                    await click('Nightline','Delete','not_the_name')
                    assert await page.locator('.person').filter(has_text='Nightline').count()==1
                    await click('Nightline','Delete','Nightline')
                    with gateway.accounts.connect() as db:
                        assert not db.execute("SELECT * FROM players WHERE name IN ('Northline','Nightline')").fetchone()
                    await page.click('#exit')
                    await page.wait_for_selector('#login',timeout=1500)
                    assert not gateway.console.session
                    await browser.close()
                    print('PASS browser, TLS, IP restriction, login, replay, search table, block, unblock, rename, reject delete, delete, registration, kick, logout')
            finally:await bridge.runner.cleanup()

if __name__=='__main__':asyncio.run(suite())


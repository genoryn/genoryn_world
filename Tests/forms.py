"""Drive hidden launcher widgets with disposable local accounts. No operator database."""
import tempfile,sys,secrets,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from identity import Accounts,digest
import signin
from PyQt5.QtCore import QTimer
from PyQt5.QtWidgets import QApplication
from PyQt5.QtWebEngineWidgets import QWebEngineView
app=QApplication(['Launcher checks'])
def test_form(action,key):
    def drive(view,page):
        def fill():
            view.grab().save(str(Path(__file__).resolve().parents[1]/'work'/('native-'+action+'.png')))
            script="""(()=>{
            let form=document.querySelector('#auth');
            if(!form || !native || ui.go.disabled)return 'bridge unavailable';
            if(mode!=='keeper')ui.name.value='NovaSeven';
            ui.key.value=%s;
            ui.go.click();return 'submitted';
            })()"""%json.dumps(key)
            page.runJavaScript(script,print)
        if action=='register':page.runJavaScript("document.querySelector('#register').click()")
        QTimer.singleShot(2200,fill)
        timer=QTimer(view);timer.setSingleShot(True);timer.timeout.connect(view.close);timer.start(7500)
    ticket=signin.prompt(db,action=='keeper',on_ready=drive)
    assert ticket
    assert db.redeem(ticket)==(('Zarazi',True) if action=='keeper' else ('NovaSeven',False))
    print('PASS launcher',action)
with tempfile.TemporaryDirectory() as tmp:
    db=Accounts(Path(tmp))
    code=secrets.token_urlsafe(24)
    password=secrets.token_urlsafe(22)
    with db.connect() as c:c.execute("INSERT INTO codes(fingerprint) VALUES(?)",(digest(code),))
    test_form('register',password)
    test_form('login',password)
    test_form('keeper',code)
    samples=[signin.generate_password() for _ in range(128)]
    assert len(set(samples))==128 and all(len(s)==24 for s in samples)
    signin.remember(db,'TempUser',samples[0])
    assert signin.saved(db)==['TempUser',samples[0]]
    assert samples[0].encode() not in db.db.with_name('last-player.dpapi').read_bytes()
    print('PASS generator and Windows encrypted profile')

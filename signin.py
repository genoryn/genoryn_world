"""Local Genoryn launcher. The room receives a one-time ticket only."""
import secrets
import json
from pathlib import Path

def generate_password():
    return secrets.token_urlsafe(18)

def remember(db, name, password):
    import win32crypt
    path=db.db.with_name("last-player.dpapi")
    payload=json.dumps([name,password]).encode("utf8")
    tmp=path.with_suffix(".new")
    tmp.write_bytes(win32crypt.CryptProtectData(payload,"Genoryn player",None,None,None,1))
    tmp.replace(path)

def saved(db):
    import win32crypt
    path=db.db.with_name("last-player.dpapi")
    if not path.exists():return None
    try:
        return json.loads(win32crypt.CryptUnprotectData(path.read_bytes(),None,None,None,1)[1])
    except Exception:
        return None

def prompt(accounts, owner=False, *, on_ready=None):
    """The Qt bridge returns only UI status to the local page. Tickets stay in Python."""
    from PyQt5.QtCore import Qt,QObject,QUrl,QFile,QIODevice,QTimer,pyqtSlot
    from PyQt5.QtWidgets import QApplication
    from PyQt5.QtGui import QColor
    from PyQt5.QtWebEngineWidgets import QWebEnginePage,QWebEngineView,QWebEngineSettings,QWebEngineScript,QWebEngineProfile
    from PyQt5.QtWebChannel import QWebChannel
    from PyQt5.QtWebEngineCore import QWebEngineUrlRequestInterceptor
    app=QApplication.instance() or QApplication(['Genoryn World'])
    base=Path(__file__).resolve().with_name('Boarding')
    address=QUrl.fromLocalFile(str(base/'index.html'))
    window=QWebEngineView()
    window.setWindowTitle('Genoryn World   /   Meridian')
    window.setMinimumSize(390,510)
    window.setContextMenuPolicy(Qt.NoContextMenu)
    bounds=app.primaryScreen().availableGeometry()
    window.resize(min(1220,bounds.width()-54),min(765,bounds.height()-70))
    window.move(bounds.center()-window.rect().center())
    result=[None]
    class Files(QWebEngineUrlRequestInterceptor):
        def interceptRequest(self,request):
            url=request.requestUrl()
            if url.isLocalFile() and Path(url.toLocalFile()).resolve().is_relative_to(base):
                return
            request.block(True)
    class Page(QWebEnginePage):
        def acceptNavigationRequest(self,url,kind,main):
            return main and url==address
        def createWindow(self,kind):
            return None
    class Entry(QObject):
        @pyqtSlot(result=str)
        def initial(self):
            return json.dumps(dict(owner=owner,profile=None if owner else saved(accounts)))
        @pyqtSlot(result=str)
        def generate(self):
            return '' if owner else generate_password()
        @pyqtSlot()
        def close(self):
            window.close()
        @pyqtSlot(str,str,str,bool,result=str)
        def submit(self,action,name,key,keep):
            if result[0] or action not in (('keeper',) if owner else ('login','register')):
                return 'Invalid entry mode.'
            try:
                token=accounts.enter(action,name.strip(),key)
            except ValueError as e:
                return str(e)
            except Exception:
                return 'Unable to open the local profile. Please try again.'
            if not owner:
                try:
                    if keep:remember(accounts,name.strip(),key)
                    else:accounts.db.with_name('last-player.dpapi').unlink(missing_ok=True)
                except Exception:
                    return 'Your account exists. Windows could not update saved details. Sign in again without remembering the password.'
            result[0]=token
            QTimer.singleShot(180,window.close)
            return ''
    profile=QWebEngineProfile('MeridianDisplay',window)
    profile.setPersistentCookiesPolicy(QWebEngineProfile.NoPersistentCookies)
    profile.setHttpCacheType(QWebEngineProfile.MemoryHttpCache)
    guard=Files(window)
    profile.setUrlRequestInterceptor(guard)
    page=Page(profile,window)
    page.setBackgroundColor(QColor(0,0,0))
    window.setPage(page)
    prefs=page.settings()
    for attr in ('LocalContentCanAccessRemoteUrls','JavascriptCanOpenWindows','JavascriptCanAccessClipboard','AllowRunningInsecureContent','PluginsEnabled','FullScreenSupportEnabled'):
        prefs.setAttribute(getattr(QWebEngineSettings,attr),False)
    channel=QWebChannel(page)
    entry=Entry(window)
    channel.registerObject('access',entry)
    page.setWebChannel(channel)
    lib=QFile(':/qtwebchannel/qwebchannel.js')
    if not lib.open(QIODevice.ReadOnly):raise RuntimeError('Qt WebChannel is unavailable.')
    bridge=QWebEngineScript()
    bridge.setWorldId(QWebEngineScript.MainWorld)
    bridge.setInjectionPoint(QWebEngineScript.DocumentCreation)
    bridge.setSourceCode(bytes(lib.readAll()).decode('utf8'))
    page.scripts().insert(bridge)
    lib.close()
    if on_ready:
        page.loadFinished.connect(lambda ok:QTimer.singleShot(400,lambda:on_ready(window,page)))
        window.setAttribute(Qt.WA_DontShowOnScreen,True)
    window.load(address)
    window.show()
    app.exec_()
    import PyQt5.sip as sip
    sip.delete(page)
    sip.delete(window)
    return result[0]

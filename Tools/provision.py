"""Windows operator provisioning. Run only on the private publishing workstation."""
from pathlib import Path
import sys,os,base64,json,secrets
import win32crypt
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT))
from identity import private_directory
PRIVATE=Path(os.environ['LOCALAPPDATA'])/'MeridianIndependentBuild'
def protect(path,data):
    with path.open('xb') as f:f.write(win32crypt.CryptProtectData(data,'Genoryn World',None,None,None,1))
def signing():
    return Ed25519PrivateKey.from_private_bytes(win32crypt.CryptUnprotectData((PRIVATE/'signing.dpapi').read_bytes(),None,None,None,1)[1])
def signed(payload):
    data=json.dumps(payload,separators=(',',':'),sort_keys=True).encode()
    return json.dumps({'payload':base64.b64encode(data).decode(),'signature':base64.b64encode(signing().sign(data)).decode()},separators=(',',':')).encode()
if __name__=='__main__':
    private_directory(PRIVATE)
    if not (PRIVATE/'signing.dpapi').exists():
        protect(PRIVATE/'signing.dpapi',Ed25519PrivateKey.generate().private_bytes_raw())

    (ROOT/'Release/public.py').write_text('PUBLIC = bytes.fromhex("'+signing().public_key().public_bytes_raw().hex()+'")\n')
    print('Independent development signing identity ready')

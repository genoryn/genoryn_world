"""Verify the publisher envelope before trusting release data or executable files."""
from pathlib import Path
import base64, hashlib, json, os, re, ssl, urllib.request, tempfile, ipaddress
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PublicKey
from public import PUBLIC
import certifi
REPO='https://github.com/genoryn/genoryn_world/releases/'
PRODUCT='genoryn-world-win64'
VERSION='0.4.12'

def number(v):
    if not re.fullmatch(r'[0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6}',v):raise ValueError('Version')
    return tuple(map(int,v.split('.')))

def verify(data,kind):
    envelope=json.loads(data)
    blob=base64.b64decode(envelope['payload'],validate=True)
    sig=base64.b64decode(envelope['signature'],validate=True)
    Ed25519PublicKey.from_public_bytes(PUBLIC).verify(sig,blob)
    record=json.loads(blob)
    if record.get('product')!=PRODUCT or record.get('kind')!=kind:raise ValueError('Wrong application')
    number(record['version'])
    return record

def hashed(f):
    with f.open('rb') as source:return hashlib.file_digest(source,'sha256').hexdigest()

def inventory(root):
    files={}
    for p in root.rglob('*'):
        if p.is_symlink() or p.is_junction():raise ValueError('Unexpected link')
        if p.is_file() and p!=root/'inventory.json':
            files[p.relative_to(root).as_posix()]=hashed(p)
    return files

def integrity(root):
    data=(root/'inventory.json').read_bytes()
    spec=verify(data,'inventory')
    if spec['version']!=VERSION or spec['files']!=inventory(root):
        raise ValueError('Files changed')
    return hashlib.sha256(data).hexdigest()

def installed_room(root):
    # Called only after validation of the publisher-signed installation inventory.
    path=root/'room.crt'
    if not path.exists():return None
    return room_identity(path)

def room_identity(path):
    from cryptography import x509
    from cryptography.hazmat.primitives import serialization
    raw=path.read_bytes()
    if not re.fullmatch(rb'-----BEGIN CERTIFICATE-----[A-Za-z0-9+/=\r\n]+-----END CERTIFICATE-----[\r\n]*',raw):
        raise ValueError('Expected exactly one public certificate')
    leaf=x509.load_pem_x509_certificate(raw)
    cert=leaf.public_bytes(serialization.Encoding.PEM).decode('ascii')
    if raw.replace(b'\r\n',b'\n').rstrip()!=cert.encode().rstrip():raise ValueError('Invalid certificate input')
    names=leaf.extensions.get_extension_for_class(x509.SubjectAlternativeName).value.get_values_for_type(x509.IPAddress)
    if len(names)!=1 or not names[0].is_global:raise ValueError('Invalid service certificate')
    return dict(address=str(names[0]),certificate=cert,port=443)

def get(url,seconds):
    return urllib.request.urlopen(url,timeout=seconds,context=ssl.create_default_context(cafile=certifi.where()))

def channel():
    with get(REPO+'latest/download/channel.json',8) as f:
        data=f.read(65537)
    if len(data)>65536:raise ValueError('Oversized channel')
    return verify(data,'channel')

def download(item,progress):
    version=item['version']
    if number(version)<=number(VERSION):raise ValueError('Update is not newer')
    total=item['size']
    if not isinstance(total,int) or not 1024<total<2**31:raise ValueError('Installer size')
    folder=Path(tempfile.mkdtemp(prefix='Meridian-'))
    name='GenorynWorld-'+version+'-Setup.exe'
    tmp=folder/'download.tmp'
    try:
        with get(REPO+'download/v'+version+'/'+name,30) as source,tmp.open('xb') as fp:
            while chunk:=source.read(512*1024):
                if fp.tell()+len(chunk)>total:raise ValueError('Excess bytes')
                fp.write(chunk)
                progress(int(100*fp.tell()/total))
        if tmp.stat().st_size!=total or hashed(tmp)!=item['sha256']:raise ValueError('Checksum')
        tmp.rename(folder/name)
        return folder/name
    finally:tmp.unlink(missing_ok=True)

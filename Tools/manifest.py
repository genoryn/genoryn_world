"""Sign only reviewed artifacts on the private Windows build workstation."""
import sys,shutil,json,hashlib,os
from pathlib import Path
from provision import signed,ROOT
sys.path.insert(0,str(ROOT/'Release'))
from trust import room_identity,VERSION,PRODUCT,inventory,hashed,integrity

folder=ROOT/'work/bundle'
dest=ROOT/'work/dist'
if sys.argv[1]=='certificate':
    room=room_identity(Path(sys.argv[2]))
    (folder/'room.crt').write_bytes(room['certificate'].encode('ascii'))
elif sys.argv[1]=='inventory':
    assert (folder/'Genoryn World.exe').stat().st_size>1000000
    assert (folder/'Game/GenorynWorld.exe').is_file()
    (folder/'inventory.json').write_bytes(signed(dict(version=VERSION,product=PRODUCT,kind='inventory',files=inventory(folder))))
    (ROOT/'work/approved.sha256').write_text(integrity(folder))
else:
    assert sys.argv[1]=='channel'
    f=dest/f'GenorynWorld-{VERSION}-Setup.exe'
    endpoint=None
    if len(sys.argv)>2:
        endpoint=room_identity(Path(sys.argv[2]))
        if endpoint!=room_identity(folder/'room.crt'):raise ValueError('Mismatched service certificate')
    elif (folder/'room.crt').exists():raise ValueError('Unexpected service certificate')
    manifest=dict(version=VERSION,product=PRODUCT,kind='channel',build=integrity(folder),sha256=hashed(f),size=f.stat().st_size,room=endpoint)
    (dest/'channel.json').write_bytes(signed(manifest))
    (dest/'SHA256SUMS.txt').write_text(''.join(hashed(p)+'  '+p.name+'\n' for p in (f,dest/'channel.json')),encoding='ascii')
    print('Signed channel',VERSION,manifest['size'],bool(endpoint))

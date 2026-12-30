"""Fail-closed wire contract shared by the isolated exporter and the website backend."""
from datetime import datetime
import json
import re
import unicodedata

ROOMS = frozenset(('Assembly Hall','Marketing','Engineering','Operations','Community','Studio 01','Studio 02','Sky Terrace'))

def unique(pairs):
    obj = {}
    for key,value in pairs:
        if key in obj:
            raise ValueError('Duplicate field')
        obj[key] = value
    return obj

def decode(raw,now):
    if not 0 < len(raw) <= 24576:
        raise ValueError('Invalid length')
    data = json.loads(raw.decode('utf-8'),object_pairs_hook=unique)
    if type(data) is not dict or data.keys() != {'version','generated_at','expires_at','meetings'}:
        raise ValueError('Unexpected envelope')
    start,end = data['generated_at'],data['expires_at']
    if type(data['version']) is not int or data['version'] != 1 or type(start) is not int or type(end) is not int:
        raise ValueError('Invalid version or clock')
    if end-start != 90 or not start-5 <= now < end:
        raise ValueError('Stale feed')
    if not isinstance(data['meetings'],list) or len(data['meetings'])>24:
        raise ValueError('Invalid meeting count')
    seen = set()
    last_stamp = ''
    for m in data['meetings']:
        if type(m) is not dict or m.keys() != {'id','starts_at','room','title'} or not all(isinstance(v,str) for v in m.values()):
            raise ValueError('Unexpected event')
        if not re.fullmatch('[0-9a-f]{24}',m['id']) or m['id'] in seen or m['room'] not in ROOMS:
            raise ValueError('Invalid ID or room')
        seen.add(m['id'])
        stamp = m['starts_at']
        if not re.fullmatch('[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z',stamp):
            raise ValueError('Invalid UTC date')
        if stamp < last_stamp:
            raise ValueError('Out-of-order event')
        last_stamp = stamp
        t = datetime.fromisoformat(stamp.replace('Z','+00:00')).timestamp()
        if t <= now-3600 or t > start+366*86400+5:
            raise ValueError('Outside publishing period')
        title = m['title']
        if title != unicodedata.normalize('NFC',title).strip() or not 2 <= len(title) <= 48:
            raise ValueError('Invalid title')
        if any((unicodedata.category(c)[0] in 'CZ' and c!=' ') or c in '<>@' for c in title):
            raise ValueError('Unsupported character')
    return data

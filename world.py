"""Condense public Genoryn mainnet data. Only two GET routes, no wallet calls."""
import collections
import functools
import itertools
import json
import re
import urllib.request

NETWORK = 'genoryn-krypton-mainnet-1'
GENESIS = '3c10136cd72a74d673257249752522e0102b6268f5b8c348ba34ae36740ca3b3'
WINDOW = 96
local = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def get(path):
    with local.open('http://127.0.0.1:30334/v1/' + path, timeout=3) as response:
        return json.load(response)


def check_id(value):
    if not re.fullmatch('[a-f0-9]{64}', value):
        raise ValueError('Malformed public ID')
    return value


def tip():
    d = get('info')
    if d['chain_id'] != NETWORK or d['genesis'] != GENESIS:
        raise ValueError('Expected Genoryn Krypton mainnet')
    return (int(d['height']), check_id(d['tip']), float(d['hashrate']),
            int(d['best_peer_height'] or 0), int(d['peers']) + 1)


@functools.lru_cache(maxsize=384)
def read_block(height, digest):
    d = get('block/' + str(int(height)))
    if d['hash'] != digest or d['header']['height'] != height:
        raise ValueError('Tip changed while building snapshot')
    return (check_id(d['header']['prev']), check_id(d['miner']),
            collections.Counter(check_id(s['miner']) for s in d['shares']
                                if s['height'] == height), int(d['header']['timestamp']))


def snapshot(head, loader=read_block):
    height, digest, rate, best, nodes = head
    shares, production, seen, links = [collections.Counter() for _ in range(4)]
    miners, history = set(), []
    prev = digest
    for n in range(height, max(0, height - WINDOW), -1):
        prev, producer, work, when = loader(n, prev)
        production[producer] += 1
        shares.update(work)
        members = set(work) | {producer}
        miners.update(members)
        seen.update(members)
        links.update(itertools.combinations(sorted(members), 2))
        history.append(dict(height=n, t=when, producer=producer, units=sum(work.values()),
                            ids=sorted(members), counts=[work[k] for k in sorted(members)]))
    # A connection represents common blocks, not a network connection or a payment.
    degree, edges = collections.Counter(), []
    for (a, b), count in sorted(links.items(), key=lambda pair: (-pair[1], pair[0])):
        if degree[a] < 3 and degree[b] < 3:
            edges.append(dict(a=a, b=b, count=count))
            degree.update([a, b])
    towers = [dict(id=k, shares=shares[k], wins=production[k], active=seen[k])
              for k in sorted(miners)]
    return dict(kind='world', nodes=nodes, height=height, hash=digest, rate=rate, best=best, live=True,
                towers=towers, edges=edges, history=history, total=sum(shares.values()))


if __name__ == '__main__':
    from pathlib import Path
    data = snapshot(tip())
    data['live'] = False
    (Path(__file__).parent / 'Game/Assets/Resources/Archive.json').write_text(
        json.dumps(data, separators=(',', ':')), encoding='ascii')
    print('Archive', data['height'], len(data['towers']), data['total'])

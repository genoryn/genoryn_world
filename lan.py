"""Opt in only. Never automatically open a network interface."""
import session, sys
print('Use this mode only on a trusted private LAN. Audio is unencrypted.')
action=input('Choose [H]ost, [Z]arazi host or [J]oin > ').strip().lower()
if action not in ('h','z','j'):
    raise SystemExit()
ip=session.private_ip(input(('Host' if action=='j' else 'Your computer')+' private IPv4 address > ').strip())
sys.argv=['session.py','--join' if action=='j' else '--lan',ip]
if action=='z':
    sys.argv.append('--zarazi')
session.main()

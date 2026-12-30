# Genoryn World 0.4.7 · Assembly service

The passenger and host outfits have been rebuilt in Blender. Look for the smoked visor, cut shoulder panels, cuff hardware, woven stole and enamel pendant. The freestanding hall microphone lights up during an address. See [player captures](GALLERY.md#windows-047) and the [test report](RENDERING-047.md).

| Control | Action |
| --- | --- |
| W A S D | Walk at 2.15 m/s forward. Backward travel and strafing are slower. |
| Hold either Shift | Walk briskly at 2.52 m/s forward. Stairs use 1.28 and 1.46 m/s. |
| Shift + E | Open the site at a laptop. |
| E | Sit or stand. The head chair is reserved for Zarazi. |
| Hold F | Speak. Release to stop transmitting. |
| G | After sitting down as Zarazi, ask the main hall to rise. |

## Speaking on the train

People in the same space hear your normal voice at full level through 4 m. Sound fades to zero at 12 m. Muted people stay muted. Nearby footfalls use one distance curve, reach up to 10 m and duck during speech.

At the head chair the microphone indicator is pale when ready and green while transmitting. Hold F to address every deck. A question from the assembly goes to the host and nearby passengers. A spectator elsewhere cannot receive the dedicated question feed. The host uses ordinary proximity voice after standing. The voice level in the passenger menu remains adjustable.

G releases occupied audience seats 1 through 100. The host, meeting suites, round table, lounges, terrace and people already standing stay in place. The server checks the role and seat, returns each listener to their saved approach point and limits successful calls to one every eight seconds. There is no lockout on sitting down again.

## Rollout

Update the room service before enabling the signed 0.4.7 client build. The welcome message includes the optional canRise flag. The client sends a rise request only on updated rooms. The server checks its own session and seat data on every call. It never takes a passenger list or destination from the player. Older clients follow the existing seat result and crowd messages. Voice continues to use 16 kHz mono PCM in 20 ms packets.

## Local candidate

The Windows setup file is **GenorynWorld-0.4.7-Setup.exe**. This build does not carry an Authenticode signature. The update channel and inventory have their own publisher signatures. Obtain published installers from the approved channel and verify the file digest before installation.

SHA-256

~~~text
be1ed2d5718d53d3f87c335a7cdee7db9005ffc39e3bb207bc39357543b9f280
~~~

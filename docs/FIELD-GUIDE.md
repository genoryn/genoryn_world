# Meridian field guide

[Overview](../README.md) · [Gallery](GALLERY.md) · [Testing and troubleshooting](TESTING.md)

## Set up your headset

Press **Tab → Audio devices**. Pick the microphone and playback device using the arrows. **Test output** plays left then right. **Test microphone** records and plays back three seconds privately. Adjust mic gain if needed. **Reset** brings it back to 100%. Use **Refresh** after plugging in a new headset.

Press **Y** to write, then **Enter**, **Numpad Enter** or **Send**. The room echoes accepted messages. If confirmation times out, press Y to review your draft before resending. **Esc** cancels.

![Chat input and send controls](gallery/048-writing.png)

## Light and weather aboard Meridian

Press **Space → Graphics** or **Tab → Graphics**. Meridian stays in perpetual night. The train turns beneath a fixed moon while cloud banks, gusts, rain and lightning continue to change. **Rain on glass** adjusts the visible water on the windows. Choose **Subtle**, **Natural** or **Heavy**. On High and Ultra, drops bend the view of the landscape. Your choice stays on this PC and leaves the shared train schedule untouched.

![Assembly Hall](gallery/cloud-assembly.jpg)

| Preset | Stone and metal | Edge smoothing | Lighting |
| --- | --- | --- | --- |
| Low | 2K | Off | Direct cabin light, simplified clouds and floor reflections |
| Medium | 2K | 2× MSAA | Window reflections and screen-space light bounce |
| High | 4K | 2× MSAA | Contact shadows, light shafts, cloud shading and camera effects |
| Ultra | 4K | 4× MSAA | Higher resolution reflections, more cloud samples and fine rain |

Adjust exposure by a quarter stop at a time. Motion blur can be disabled on High and Ultra. Reset restores High, Natural rain, neutral exposure and motion blur. If you see **Streaming surfaces**, you can keep walking while maps load. Hardware and available graphics memory affect performance.

[View the new journey in pictures](GALLERY.md#windows-047) · [Read the build notes](RELEASE.md)


Hold either **Shift** while walking for a quicker pace. Release to slow down. **Shift + E** still opens the site by a laptop.

## A first trip in six stops

### 01 · The network gallery

![Lower deck and network gallery](gallery/cloud-aisle.jpg)

Walk straight toward the circular table. Before reaching the first bank of server racks, turn toward either window. The tall white frames are mirrors. Stand two or three steps back to see the entire character. Turn slightly to see the model in the background. Try **1** for a greeting.

### 02 · The last 96 blocks

![Interactive model](gallery/cloud-model.jpg)

Stop when the **E · Browse blocks** prompt appears. Use the wheel or the left and right arrows to change blocks. Compare the producer ID, shares and number of contributors. Press **Home** to visit the oldest block available. Press **End** for the latest. Exit using **E** before walking.

The model uses a moving window. A tower leaving that window does not mean the miner has stopped working. The game does not publish names, balances or a list of peer addresses on the model.

### 03 · The assembly hall

![The aisles between the rows in the hall](gallery/cloud-seats.jpg)

Walk around the table on either side. Continue down a side aisle past the stairway to reach the hall on the same deck. Aim toward a seat and use **E** to sit or stand. Each seat has a single occupant. Only the authenticated host can occupy the central chair. The host’s voice reaches the whole train only while seated there.

#### Calling the hall

![View from the microphone](gallery/cloud-mic.jpg)

Once seated as Zarazi, hold **F** to use the green-lit microphone. Press **G** to call the audience to its feet. This affects seats 1–100 only. Everyone else keeps their seat. The action has an eight-second cooldown. If G is absent, check that both the server and player are updated.

#### Asking a question

When Zarazi is in the host chair, **Tab** shows **Assembly question** for other passengers in the hall. Hold **F** as you normally would. Zarazi can hear you even from the first row, and anyone nearby can also hear you. This is not a private call. The rest of the train hears the host’s response. Standing up from the host chair ends the broadcast and the return feed.

In everyday conversation, stay within four metres to hear the other person at full volume. **Tab → Voice volume** changes your own playback in steps of 25%. Your microphone gain is handled automatically.

### 04 · Find a meeting

![The on-board schedule with demonstration events](gallery/Schedule-042.png)

Open **Space**. Read the local date and UTC offset first. The clock in each card is the local start time. The tag at the right tells you who can see the meeting. A meeting marked **Started** remains visible for up to one hour after its start. Turn the page with the wheel or arrows. A calendar entry does not reserve a seat.

| Destination | How to get there |
| --- | --- |
| Assembly Hall | Stay downstairs and walk around the central stairs |
| Studio 01 and 02 | Climb the stairs and head toward the rear observation lounge |
| Marketing and Engineering | Check the rooms directly ahead after the stairs |
| Community and Operations | Continue farther toward the forward observation area |
| Sky Terrace | Follow **R** to the upper door at the station |

### Gravity Run · Upper platform

![Gravity Run waiting at the station](gallery/cloud-car.jpg)

[Watch Cloud Spiral](https://genoryn.io/world#movie) and select **Gravity Run** to jump to 00:40.

The train visits two different stops. Press **R** for the door on the right above the network model. The timetable follows network speed between stations. The one-minute ride follows a 3.08 km course. After the second miner opening, the train banks twice around the cloud spiral and climbs out on the return leg.

| Time after train stops | What to do |
| --- | --- |
| 0–2 s | Wait for the door to open. |
| 2–32 s | Approach the left or right aisle and press **E** to board or leave. The server reserves the first valid request for each seat. |
| 32–33 s | Restraints close. Once locked you stay seated until the car returns. |
| 33–93 s | Look around with the mouse. The track climbs to 171 m above the local datum and dives to −73 m. Wind and camera angle follow the car. |
| 93–110 s | Step onto the platform. Automatic guidance brings you back aboard before departure. |

**Motion notice.** This optional sequence includes steep drops, banked turns, rapid acceleration, lightning and thunder. You can watch it from the train instead. A missed ride means waiting for the next circuit.

### Sky Council and screening room

On the upper deck walk toward the rear for the second ten-seat table. At the opposite end, use **E** at one of eight seats. The projector alternates between *The Next Block* and *Meridian*. **V** changes your local film audio. A seated host can press **P** to advance the shared programme. The room sends timing information. Each computer plays its installed videos, with no remote video URLs, file uploads or desktop sharing.

### 05 · The sky terrace

![Sheltered terrace](gallery/cloud-canopy.jpg)

Watch the arrival countdown in the upper right corner. The train slows before the platform aligns. Only step out when the door opens. Toward departure, the return sequence guides passengers back inside. The interval between stops varies with the smoothed hash rate.

### 06 · The aft salon

Return to the lower deck. Walk away from the assembly hall, past the model and toward the rear glass. The ten chairs surround one table. Stand behind an empty chair, face its back and press **E**. Your passenger steps around the backrest and turns inward. Let the animation finish before you stand with **E**. Hold **F** to talk to the people nearby. Anyone in earshot can hear you here.

![Passengers in the aft salon](gallery/cloud-salon.jpg)

The music comes from speakers overhead. It is quieter behind partitions and dips when people speak. **M** controls music on your machine. It leaves other passengers’ settings alone.

## When the view looks wrong

- **Archive** means the scene is using a recorded snapshot. Check the independent passenger status before assuming the network session ended.
- **Syncing** means the data source still has blocks to process. Heights may advance rapidly during catch-up.
- **No meetings scheduled** is a valid empty schedule. A private invitation only appears on the account selected by the host.
- **No sound from another player** can mean another deck, a closed meeting area, distance, a muted player or a disabled voice service. Start by standing together and checking **Tab**.
- A failed integrity check requires a clean copy from a verified release. Do not turn off signature verification.

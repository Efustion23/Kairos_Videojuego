# Prompts de banda sonora — KAIROS

Prompts para generar la música de los 3 escenarios con Suno, Udio u otro generador. Todos son **instrumentales**, sin voces cantadas y pensados para **loop** (inicio y final con la misma energía, sin fade).

La música se carga desde `Assets/Kairos/Resources/Music/<nombre>.ogg`. Hoy la infiltración usa `passages` (sigilo) y `urgent` (alarma) para los tres barcos. Si se quiere una pista distinta por barco, guardar con los nombres sugeridos y pedir el cambio en `InfiltrationController.Hud.cs` (una línea).

Regla común para pegar al final de cada prompt:

> instrumental, no vocals, seamless loop, no fade in or fade out, 2:30, mixed quiet enough to sit under dialogue and sound effects

---

## 1. Atlántico Sur, milla 201 — *Hai Feng 77* (potero, 90 m)

Mar frío y abierto, noche, cientos de lámparas de los poteros encendidas en el horizonte. Sensación: soledad, frío y luz artificial.

**Sigilo / exploración** → `passages_haifeng.ogg`

> Dark ambient stealth score, 70 BPM, D minor. Cold South Atlantic night at sea. Low bowed cello drones, sparse prepared piano notes, distant metallic hull groans, shimmering high synth pads that feel like hundreds of fishing lamps on the horizon. Very slow pulse from a muted kick like a ship engine far below deck. Tense, lonely, patient. Cinematic, minimal.

**Alarma** → `urgent_haifeng.ogg`

> Tense action stealth-break cue, 128 BPM, D minor. Pounding taiko and metal pipe percussion, staccato low strings in ostinato, ship alarm-like synth stabs, rising brass swells. Cold industrial ocean atmosphere, urgency of being discovered aboard a fishing vessel at night. Driving, relentless, no melody resolution.

---

## 2. Golfo de Guinea — *Kestrel Explorer* (arrastrero, 85 m)

Agua tibia y densa, humedad, apagones del AIS, licencia falsificada. Sensación: calor, peligro escondido y engaño.

**Sigilo / exploración** → `passages_kestrel.ogg`

> Humid tropical night stealth ambient, 76 BPM, A Phrygian. West African coastal atmosphere without clichés: soft talking drum played very low and slow, muted kalimba fragments, warm detuned synth pads, deep sub bass drone, distant thunder. Slow, sweaty, suspicious mood aboard a rusty trawler hiding its signal. Minimal and dark.

**Alarma** → `urgent_kestrel.ogg`

> Urgent chase cue, 132 BPM, A Phrygian. Fast djembe and shaker grooves layered with heavy industrial hits, distorted bass synth, tremolo strings, rhythmic clanging chains. Hot, chaotic and dangerous, like an alarm going off on a trawler in the Gulf of Guinea. Cinematic and aggressive, no vocals.

---

## 3. Océano Índico Occidental — *Oceanic Crown 9* (palangrero, 95 m)

Un barco que lleva años sin tocar puerto, tripulación olvidada, mar enorme y calmo. Sensación: encierro, cansancio y tristeza contenida.

**Sigilo / exploración** → `passages_crown.ogg`

> Melancholic dark ambient stealth score, 66 BPM, E minor. Endless Indian Ocean at night. Solo bansuri-like breathy flute far in the background, sustained santoor and hammered dulcimer tremolos, low string drones, slow heartbeat percussion. Feeling of people trapped at sea for years. Sad, restrained, hypnotic, cinematic.

**Alarma** → `urgent_crown.ogg`

> High tension discovery cue, 124 BPM, E minor. Tabla and frame drum in fast rhythmic patterns mixed with deep cinematic percussion, low brass blasts, frantic string ostinato, metallic scraping textures. Danger aboard a huge tuna longliner. Driving, desperate, no vocals.

---

## Pistas comunes (opcionales)

Por si se quiere rehacer las pistas que ya existen con el mismo tono:

| Pista | Dónde suena | Prompt |
|---|---|---|
| `title` | Menú | Slow cinematic main theme, 60 BPM, D minor, solo piano and low strings, distant ocean, hopeful but grave, investigation of human rights at sea |
| `sector` | Fase 1 (rastreo) | Data-driven investigative ambient, 90 BPM, soft arpeggiated synths, subtle electronic pulse, satellite and radar feel, focused and curious |
| `underwater` | Fase 2 (sonar) | Deep underwater ambient, 60 BPM, muffled sub drones, sonar ping textures, slow bubbles, pressure and darkness |
| `victory` | Rescate logrado | Short emotional resolution, 70 BPM, D major, strings and piano, relief, dawn over the sea, 45 seconds, ends cleanly |

## Después de generar

1. Exportar en `.ogg` (o `.wav` y convertir con `ffmpeg -i pista.wav -c:a libvorbis -q:a 5 pista.ogg`).
2. Revisar que el loop no tenga corte: escuchar el final y el inicio juntos.
3. Guardar en `Assets/Kairos/Resources/Music/` (los `.ogg` van por Git LFS).
4. Anotar la licencia del generador en `Assets/Kairos/Resources/Sfx/LICENCIAS.txt` o en un archivo junto a la música.

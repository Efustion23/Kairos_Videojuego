# 🎨 Guía de Arte y Audio

Cómo añadir recursos de arte y sonido al proyecto sin romper nada.

## Dónde va cada cosa
| Recurso | Carpeta |
| :--- | :--- |
| Personajes | `Assets/Kairos/Models/<Nombre del personaje>/` |
| Props CC0 | `Assets/Kairos/Models/Props/` |
| Barcos y vehículos `.glb` | `Assets/Kairos/Models/Vehicles/` |
| Música | `Assets/Kairos/Resources/Music/` |
| Efectos de sonido | `Assets/Kairos/Resources/Sfx/` |
| Shaders | `Assets/Kairos/Shaders/` |
| Audio espacial, mixer, lluvia y niebla | `Assets/Kairos/Arte y audio/` |

## Formatos recomendados
| Tipo | Formato | Notas |
| :--- | :--- | :--- |
| Modelos | `.glb` / `.fbx` | Escala en metros, eje Y hacia arriba |
| Texturas | `.png` / `.jpg` | Potencias de 2 (1024, 2048) |
| Música | `.ogg` | Bucles sin silencio al inicio/final |
| Efectos | `.wav` / `.ogg` | Ganancia normalizada |

Todos estos formatos se guardan con **Git LFS** (ver `.gitattributes`).

## Licencias
- Usa preferentemente recursos **CC0** (Poly Haven, Kenney, OpenGameArt).
- Cada recurso de terceros se registra en `Assets/Kairos/LICENCIAS.txt` con autor, licencia y enlace.
- No subas recursos con licencia desconocida o que prohíba su redistribución.

## Checklist al añadir un recurso
- [ ] Está en la carpeta correcta.
- [ ] Se sube por LFS (`git lfs ls-files` lo muestra).
- [ ] Está registrado en `LICENCIAS.txt`.
- [ ] Si lo coloca el generador, el cambio está en `KairosBuilder*.cs` y no en la escena.

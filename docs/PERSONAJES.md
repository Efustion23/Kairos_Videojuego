# 🧑‍✈️ Modelos de Personajes

Modelos de personajes incluidos en `Assets/Kairos/Models/`. Cada uno tiene su propia carpeta.

| Carpeta | Personaje |
| :--- | :--- |
| `Protagonista/` | Inspector civil (jugador) |
| `Capitan/` | Capitán del buque |
| `Guardia/` | Guardias de seguridad a bordo |
| `Ari Wibowo/` | Tripulante |
| `Moussa Diallo/` | Tripulante |
| `Rodel Santos/` | Tripulante |
| `Thant Zin/` | Tripulante |

## Cómo se usan
- El generador los coloca en las escenas (`KairosBuilderFigures.cs`).
- Las animaciones se preparan con `Kairos > Importar animaciones` (`KairosAnimBuilder.cs`).
- En juego, los tripulantes usan `PersonNpc.cs` / `Walker.cs` y los guardias `GuardAI.cs`.

## Al añadir un personaje nuevo
1. Crea su carpeta en `Assets/Kairos/Models/<Nombre>/`.
2. Importa el modelo como *Humanoid* para compartir animaciones.
3. Regístralo en `Assets/Kairos/LICENCIAS.txt` si es de terceros.
4. Añádelo al generador, nunca directamente a la escena.

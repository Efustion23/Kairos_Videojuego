# ⚙️ Guía del Generador del Juego

KAIROS construye sus escenas, barcos y vehículos **por código** desde el editor de Unity.
Esto evita conflictos de merge en escenas y mantiene todo reproducible.

## Menús disponibles
| Menú | Qué hace |
| :--- | :--- |
| `Kairos > Generar juego` | Regenera las 7 escenas, los barcos de la Fase 3, la lancha y los props |
| `Kairos > Importar animaciones` | Prepara las animaciones de los personajes |
| `Kairos > Compilar ejecutable (.exe)` | Genera el build de Windows |

## Qué produce
| Salida | Carpeta |
| :--- | :--- |
| Escenas | `Assets/Kairos/Scenes/` |
| Prefabs de barcos, lancha y props | `Assets/Kairos/Prefabs/` |
| Mallas y materiales generados | `Assets/Kairos/Generated/` |

## Reglas de oro
1. **No edites a mano** escenas, prefabs generados ni `Generated/`: se sobrescriben.
2. Los cambios permanentes van en `Assets/Kairos/Scripts/Editor/KairosBuilder*.cs`.
3. Ejecuta el generador **fuera de Play Mode**.
4. Después de un `git pull` con cambios en el generador, vuelve a generar.
5. Si hay conflicto en un archivo generado, acepta cualquier lado y regenera.

## Dónde tocar según lo que quieras cambiar
| Quiero cambiar… | Archivo |
| :--- | :--- |
| La estructura o el aparejo de un barco | `KairosBuilderShip.cs` |
| La lancha o el dron | `KairosBuilderVehicles.cs` |
| Objetos y decoración | `KairosBuilderProps.cs` |
| Evidencias colocadas | `KairosBuilderEvidence.cs` |
| Personajes | `KairosBuilderFigures.cs` |
| Iluminación y aspecto | `KairosBuilderLook.cs` |
| Mallas procedurales | `KairosBuilderMeshes.cs` |

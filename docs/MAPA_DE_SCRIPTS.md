# 🧭 Mapa de Scripts

Guía de orientación para encontrar rápido dónde vive cada parte del código.
Todo el código está en `Assets/Kairos/Scripts/`.

## Core/ — sistemas compartidos
| Script | Responsabilidad |
| :--- | :--- |
| `Game.cs` | Estado de la partida y ajustes del jugador |
| `CaseData.cs` | Datos y reglas del caso activo |
| `SectorTheme.cs` | Ambientación propia de cada sector |
| `UI.cs` | Utilidades comunes de interfaz |
| `Music.cs` / `Sfx.cs` | Música y efectos de sonido |
| `Ocean.cs` / `Buoy.cs` | Océano y flotación |
| `RainFx.cs` | Efecto de lluvia |
| `Mats.cs` | Materiales compartidos |
| `PerfMonitor.cs` | Contador de FPS (F3) |
| `Credits.cs` | Créditos |
| `Spin.cs` | Rotación decorativa |

## Menu/
| Script | Responsabilidad |
| :--- | :--- |
| `MenuController.cs` | Base KAIROS: misión, mejoras, opciones y códice |

## Phase1/ — Rastreo satelital
| Script | Responsabilidad |
| :--- | :--- |
| `RastreoController.cs` | Lógica y UI de la fase de rastreo |
| `EarthMap.cs` | Globo / mapa terrestre |

## Phase2/ — Sonar
| Script | Responsabilidad |
| :--- | :--- |
| `SonarController.cs` | Lancha, pulso de sonar, hidrófono y dron |
| `SonarController.Thermal.cs` | Vista térmica |
| `SonarController.Ui.cs` | Interfaz de la fase |

## Phase3/ — Infiltración
| Script | Responsabilidad |
| :--- | :--- |
| `InfiltrationController*.cs` | Orquestación de la fase (HUD, objetivos, personas, salidas) |
| `PlayerAgent.cs` | Movimiento, cámara forense e interacción del jugador |
| `GuardAI.cs` / `GuardState.cs` / `VisionFan.cs` | IA de guardias y cono de visión |
| `PersonNpc.cs` / `Walker.cs` / `HumanoidMotion.cs` | Tripulantes y animación humanoide |
| `Interactable.cs` / `EvidenceProp.cs` / `LockedDoor.cs` | Objetos interactuables y evidencias |
| `SecurityCam.cs` / `BridgeConsole.cs` | Cámaras CCTV y consola del puente |
| `ExitZone.cs` / `Layers.cs` | Zonas de salida y capas de física |

## Phase4/ — Juicio
| Script | Responsabilidad |
| :--- | :--- |
| `JuicioController.cs` | Juicio, grafo financiero, repatriación y epílogo |

## Editor/ — Generador (no se incluye en el build)
| Script | Responsabilidad |
| :--- | :--- |
| `KairosBuilder.cs` | Punto de entrada: `Kairos > Generar juego` y `Kairos > Compilar ejecutable (.exe)` |
| `KairosBuilderShip.cs` | Construcción de los barcos de la Fase 3 |
| `KairosBuilderVehicles.cs` | Lancha y vehículos |
| `KairosBuilderProps.cs` / `KairosBuilderEvidence.cs` | Props y evidencias |
| `KairosBuilderFigures.cs` / `KairosAnimBuilder.cs` | Personajes y animaciones (`Kairos > Importar animaciones`) |
| `KairosBuilderMeshes.cs` / `KairosBuilderLook.cs` | Mallas procedurales y aspecto visual |
| `NoReloadWhilePlaying.cs` | Evita recompilar durante Play Mode |

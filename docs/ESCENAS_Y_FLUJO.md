# 🗺️ Escenas y Flujo de Juego

Las 7 escenas viven en `Assets/Kairos/Scenes/` y **las crea el generador** (`Kairos > Generar juego`).
No se editan a mano: cualquier cambio manual se pierde al regenerar.

| # | Escena | Fase | Contenido principal | Controlador |
| :-: | :--- | :--- | :--- | :--- |
| 0 | `00_Menu` | Base KAIROS | Misión, mejoras, opciones y códice | `Menu/MenuController.cs` |
| 1 | `01_Rastreo` | Fase 1 — Macro | Globo 3D, AIS, SAR, VIIRS e Índice de Riesgo | `Phase1/RastreoController.cs` |
| 2 | `02_Sonar` | Fase 2 — Mid | Lancha, sonar, hidrófono y dron térmico | `Phase2/SonarController*.cs` |
| 3 | `03_Infiltracion` | Fase 3 — Micro | Sector 1 · Atlántico Sur · *Hai Feng 77* | `Phase3/InfiltrationController*.cs` |
| 3b | `03_Infiltracion_S2` | Fase 3 — Micro | Sector 2 · Golfo de Guinea · *Kestrel Explorer* | `Phase3/InfiltrationController*.cs` |
| 3c | `03_Infiltracion_S3` | Fase 3 — Micro | Sector 3 · Índico Occidental · *Oceanic Crown 9* | `Phase3/InfiltrationController*.cs` |
| 4 | `04_Juicio` | Fase 4 — Meta | Grafo financiero, sentencia, repatriación y epílogo | `Phase4/JuicioController.cs` |

## Flujo

```mermaid
flowchart TD
    M["00_Menu<br/>Base KAIROS"] --> R["01_Rastreo"]
    R --> S["02_Sonar"]
    S --> I1["03_Infiltracion (S1)"]
    S --> I2["03_Infiltracion_S2"]
    S --> I3["03_Infiltracion_S3"]
    I1 --> J["04_Juicio"]
    I2 --> J
    I3 --> J
    J --> M
```

La escena de infiltración que se carga depende del sector del caso activo
(ver `Core/CaseData.cs` y `Core/SectorTheme.cs`).

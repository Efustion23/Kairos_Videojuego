# ✨ Shaders del Proyecto

Shaders propios del juego, en `Assets/Kairos/Shaders/` (pipeline URP).

| Shader | Uso |
| :--- | :--- |
| `Ocean.shader` | Superficie del océano y oleaje |
| `NightSky.shader` | Cielo nocturno |
| `SonarSweep.shader` | Barrido del sonar en la Fase 2 |
| `Glow.shader` | Brillo de elementos destacados |

## Materiales relacionados (`Assets/Kairos/Resources/`)
| Material | Uso |
| :--- | :--- |
| `KSonarSweep.mat`, `KSonarRadialSweep.mat`, `KSonarScreenSweep.mat` | Variantes del barrido de sonar |
| `KGlow.mat` | Brillo |
| `KInspectableOutline.mat` | Contorno de objetos inspeccionables |
| `KBoatWakeFoam.mat` | Espuma de la estela de la lancha |

El módulo `Assets/Kairos/Arte y audio/Shaders/` contiene shaders adicionales de ambientación.

## Recomendaciones
- Prueba cualquier cambio de shader en las tres escenas de infiltración y en `02_Sonar`.
- Comprueba el rendimiento con **F3** tras modificar shaders del océano.
- Mantén compatibilidad con URP; no uses shaders del pipeline integrado (Built-in).

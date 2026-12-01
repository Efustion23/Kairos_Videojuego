# 🎮 Controles de KAIROS: Sombras en Altamar

> Referencia rápida de teclado y ratón por fase. Extraída directamente del código actual
> (`Assets/Kairos/Scripts`); si un control cambia en el código, actualiza esta tabla.

## Global

| Tecla | Acción | Origen |
| :---: | :--- | :--- |
| **F3** | Mostrar / ocultar el contador de FPS | `Core/PerfMonitor.cs` |

## Fase 1 — Rastreo satelital (`01_Rastreo`)

| Tecla | Acción | Origen |
| :---: | :--- | :--- |
| **Tab** | Abrir / cerrar panel | `Phase1/RastreoController.cs` |
| **Esc** | Alejar la vista cuando hay zoom sobre un buque | `Phase1/RastreoController.cs` |

## Fase 2 — Sonar y dron térmico (`02_Sonar`)

**Lancha**

| Tecla | Acción |
| :---: | :--- |
| **W / S** | Acelerar / retroceder |
| **A / D** | Timón a babor / estribor |
| **Espacio** | Lanzar pulso de sonar (con enfriamiento) |
| **H** (mantener) | Escuchar con el hidrófono (requiere estar dentro de alcance) |
| **T** | Desplegar el dron |
| **Tab** | Abrir / cerrar panel |
| **Esc** | Pausa |

**Dron (vuelo libre)**

| Tecla | Acción |
| :---: | :--- |
| **W / S** | Avanzar / retroceder |
| **A / D** | Girar |
| **E / Espacio** | Subir |
| **Q / Ctrl izq.** | Bajar |
| **Shift izq.** | Impulso |
| **F** | Alternar vista térmica |
| **T** | Volver a la lancha |

Origen: `Phase2/SonarController.cs`

## Fase 3 — Infiltración (`03_Infiltracion`, `_S2`, `_S3`)

| Entrada | Acción | Origen |
| :---: | :--- | :--- |
| **W A S D** | Moverse | `Phase3/PlayerAgent.cs` |
| **Ratón** | Mirar | `Phase3/PlayerAgent.cs` |
| **Shift izq.** | Correr (consume resistencia) | `Phase3/PlayerAgent.cs` |
| **C / Ctrl izq.** | Agacharse (alternar) | `Phase3/PlayerAgent.cs` |
| **Clic derecho** (mantener) | Apuntar con la cámara forense | `Phase3/PlayerAgent.cs` |
| **Clic izquierdo** | Tomar fotografía de evidencia | `Phase3/PlayerAgent.cs` |
| **E** | Interactuar (pulsar o mantener según el objeto) | `Phase3/PlayerAgent.cs` |
| **Q** | Usar herramienta | `Phase3/PlayerAgent.cs` |
| **F** | Usar visor | `Phase3/PlayerAgent.cs` |
| **Tab** | Abrir el maletín de pruebas | `Phase3/InfiltrationController.cs` |
| **Esc** | Pausa / cerrar ventana abierta | `Phase3/InfiltrationController.cs` |

> La sensibilidad del ratón se ajusta desde **Opciones** en la Base KAIROS.

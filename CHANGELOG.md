# Changelog — KAIROS: Sombras en Altamar (Milla 201)

## [v1.0] - 2026-12-02 (Evaluación Final)

### Juego Completo (4 Fases · 3 Sectores · 7 Escenas)
- **Fase 1 (`01_Rastreo`):** Globo terráqueo 3D interactivo con capas satelitales AIS, VMS, VIIRS, Radar SAR y Óptica, raycast frontal sin clics fantasma en la cara oculta y paneles minimizables (`Tab`).
- **Fase 2 (`02_Sonar`):** Lancha de inspección, sonar acústico de casco, **dron 3D de vuelo libre** (`Drone_3D.prefab`) con 4 hélices animadas, sospecha por altitud (`< 19 m`) y **cámara térmica FLIR X-Ray (`F`)** que revela compartimentos `K1–K5` y las 3 firmas humanas en `K4`.
- **Fase 3 (`03_Infiltracion`, `_S2`, `_S3`):** Abordaje nocturno en 3 buques diferenciados (*Hai Feng 77*, *Kestrel Explorer*, *Oceanic Crown 9*) con IA de guardias (NavMesh + FSM), **huida autónoma de prisioneros hacia la lancha** (esprint/repliegue según riesgo y asiento bajo farol rojo), y **cámaras CCTV 3D con cono volumétrico recortado por 18 `Physics.Raycast`**.
- **Fase 4 (`04_Juicio`):** Resolución judicial con veredicto dinámico de Victoria o Derrota según evidencias recolectadas y testimonios.

### Arte 3D, Iluminación, Clima y Audio
- **23 modelos 3D `.glb` reales** integrados vía Git LFS (literas, lockers, máquina de hielo, generador, motor diésel, compresores, cabina sanitaria, estanterías, extintores con soporte metálico, lámparas de techo 3D con brazos de acero, pasaportes y candados) con colliders sólidos y **0 bloqueos en escaleras**.
- **Climas y atmósferas diferenciados por sector:** Atlántico Sur (noche polar azul + lluvia moderada), Golfo de Guinea (crepúsculo naranja + neblina cálida densa + 0 lluvia), Océano Índico (tormenta monzónica índigo-violeta + relámpagos + lluvia intensa).
- **Banda sonora adaptativa original por barco** (`passages_*` / `urgent_*` con crossfade y reanudación) + **17 SFX diegéticos** (pisadas en acero y cubierta mojada, olas, sala de máquinas, quejidos y gritos).

### Calidad y Documentación
- **105 / 105 pruebas EditMode en verde** (0 errores de compilación, 0 `.meta` faltantes o huérfanos).
- `KAIROS_GDD_v2.docx` actualizado y **16 guías técnicas** en `docs/`.
- Listo para build WebGL y publicación en **Unity Play**.

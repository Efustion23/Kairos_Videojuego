# 📦 Checklist de Build y Publicación

Lista para preparar una versión jugable (`KAIROS.exe`) antes de subirla a *Releases*.

## Antes de compilar
- [ ] Estás en `main` actualizado (`git pull`) y con `git lfs pull` hecho.
- [ ] La consola de Unity no muestra errores.
- [ ] `Kairos > Generar juego` ejecutado sin errores.
- [ ] Test Runner → EditMode → **Run All** en verde.
- [ ] Las 7 escenas están en `File > Build Profiles` en el orden correcto (`00_Menu` primero).
- [ ] `Assets/Kairos/LICENCIAS.txt` actualizado con cualquier recurso nuevo.

## Compilar
- [ ] Menú `Kairos > Compilar ejecutable (.exe)`.
- [ ] La carpeta resultante contiene `KAIROS.exe` y su carpeta `_Data`.

## Probar el ejecutable
- [ ] Arranca sin instalación desde una carpeta limpia.
- [ ] Recorrido completo: Menú → Rastreo → Sonar → Infiltración → Juicio.
- [ ] F3 muestra los FPS; rendimiento aceptable.
- [ ] Audio, música y opciones funcionan.

## Publicar
- [ ] Comprimir la carpeta del build en `.zip`.
- [ ] Crear el *Release* en GitHub con etiqueta `vX.Y.Z` y notas de cambios.
- [ ] Adjuntar el `.zip` (no subir builds al repositorio: `Build/` está en `.gitignore`).

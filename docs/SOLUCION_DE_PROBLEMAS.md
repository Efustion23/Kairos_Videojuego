# 🩺 Solución de Problemas Frecuentes

## Git y Git LFS

**Las texturas o modelos aparecen vacíos / los archivos pesan unos pocos bytes.**
Son punteros de LFS sin descargar. Ejecuta:
```bash
git lfs install
git lfs pull
```

**`Filename too long` al clonar en Windows.**
```bash
git config --global core.longpaths true
```
y clona en una ruta corta (por ejemplo `C:\dev\Kairos_Videojuego`).

**Conflictos en escenas (`.unity`).**
Las escenas salen del generador: en vez de resolver el conflicto a mano, acepta cualquiera de los lados y vuelve a ejecutar `Kairos > Generar juego`.

## Unity

**Materiales en color rosa/magenta.**
El proyecto usa URP. Verifica en `Project Settings > Graphics` que esté asignado un asset de `Assets/Settings/`.

**Mis cambios en una escena desaparecieron.**
Las escenas se regeneran. Los cambios permanentes van en `Assets/Kairos/Scripts/Editor/KairosBuilder*.cs`.

**El menú `Kairos` no aparece.**
Hay errores de compilación. Revisa la consola, corrígelos y espera a que Unity recompile.

**El juego va lento.**
Pulsa **F3** para ver los FPS y comprueba en `Project Settings > Quality` el nivel activo.

**Los tests no aparecen en el Test Runner.**
Comprueba que `Assets/Kairos/Tests/EditMode/Kairos.Tests.asmdef` esté presente y que no haya errores de compilación.

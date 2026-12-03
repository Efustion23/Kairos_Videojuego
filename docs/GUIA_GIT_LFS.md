# 🗃️ Guía de Git LFS en KAIROS

El repositorio guarda los archivos pesados (modelos, texturas, audio, vídeo, fuentes) con **Git LFS**.
Los patrones están en `.gitattributes`.

## Configuración inicial (una sola vez)
```bash
git lfs install
```

## Comandos del día a día
| Comando | Para qué |
| :--- | :--- |
| `git lfs pull` | Descargar los archivos LFS de la rama actual |
| `git lfs ls-files` | Ver qué archivos están en LFS |
| `git lfs status` | Ver archivos LFS pendientes de commit |
| `git lfs track "*.ext"` | Añadir un nuevo tipo de archivo a LFS (modifica `.gitattributes`) |

## Tipos que ya van por LFS
Modelos (`.fbx`, `.obj`, `.blend`, `.glb`, `.gltf`, `.dae`), imágenes (`.png`, `.jpg`, `.psd`, `.tga`, `.exr`, `.hdr`, `.tif`),
audio (`.wav`, `.mp3`, `.ogg`, `.aif`), vídeo (`.mp4`, `.mov`, `.webm`), fuentes (`.ttf`, `.otf`),
binarios (`.dll`, `.so`, `.aar`, `.bundle`, `.unitypackage`) y comprimidos (`.zip`, `.7z`, `.rar`, `.tar`).

## Problemas típicos
- **Archivo de pocos bytes con texto `version https://git-lfs...`** → falta `git lfs pull`.
- **Cuota de LFS superada** → no subas builds ni vídeos de prueba; usa *Releases* para los builds.
- **Un archivo pesado se subió sin LFS** → avisa al equipo antes de reescribir historial.

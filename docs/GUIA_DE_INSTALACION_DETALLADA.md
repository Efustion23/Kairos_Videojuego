# 🛠️ Guía de Instalación Detallada

Complementa el *Inicio Rápido* del `README.md` con todos los pasos y requisitos.

## 1. Requisitos
| Herramienta | Versión |
| :--- | :--- |
| Unity Hub | Última disponible |
| Unity Editor | **6000.3.x LTS** (ver `ProjectSettings/ProjectVersion.txt`) |
| Git | 2.40 o superior |
| Git LFS | 3.x |
| IDE | Visual Studio 2022 o Rider (ver `.vsconfig`) |

Módulo de Unity recomendado: *Windows Build Support*.

## 2. Clonar el repositorio
```bash
git lfs install
git clone https://github.com/Efustion23/Kairos_Videojuego.git
cd Kairos_Videojuego
git lfs pull
```

> 💡 **Windows:** si el clon falla con `Filename too long`, activa rutas largas y clona en una carpeta corta (por ejemplo `C:\dev`):
> ```bash
> git config --global core.longpaths true
> ```

## 3. Abrir en Unity
1. Unity Hub → **Add** → selecciona la carpeta del repositorio.
2. Abre con la versión 6000.3.x. La primera importación tarda varios minutos (crea `Library/`).

## 4. Generar el juego
Menú **`Kairos > Generar juego`** (fuera de Play Mode). Esto crea escenas, barcos y lancha.

## 5. Verificar
- `Window > General > Test Runner > EditMode > Run All` → todo en verde.
- Abre `Assets/Kairos/Scenes/00_Menu.unity` y pulsa **Play**.

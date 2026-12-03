# 🧪 Guía de Pruebas Automatizadas

## Dónde están
`Assets/Kairos/Tests/EditMode/`

| Archivo | Qué cubre |
| :--- | :--- |
| `CaseRulesTests.cs` | Reglas del caso (datos y condiciones de avance) |
| `RastreoRulesTests.cs` | Reglas de la Fase 1 de rastreo |
| `Kairos.Tests.asmdef` | Ensamblado de pruebas EditMode |

El módulo de arte y audio tiene sus propias pruebas en `Assets/Kairos/Arte y audio/Tests/`.

## Cómo ejecutarlas
1. `Window > General > Test Runner`.
2. Pestaña **EditMode** → **Run All**.
3. Todo debe quedar en verde antes de abrir un Pull Request.

## Desde la línea de comandos (opcional)
```bash
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile -
```

## Buenas prácticas
- Una prueba por regla: nombre descriptivo del comportamiento esperado.
- Las pruebas EditMode no deben cargar escenas ni depender del generador.
- Si corriges un bug de reglas, añade primero la prueba que lo reproduce.

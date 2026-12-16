# 02. Librerías, Dependencias y Portabilidad

> **Versión:** Ejecutiva + Técnica | [Ver matriz completa de 25 `using`](../02-librerias-y-dependencias.md) | [Volver al Índice](README.md)

---

## 1. Stack Activo vs. Paquetes de Plantilla sin Uso

El archivo [`Packages/manifest.json`](../../Packages/manifest.json) conserva la plantilla completa de Unity 2D URP (`17` paquetes UPM + `35` módulos integrados), pero el código propio solo utiliza activamente un subconjunto reducido:

| Categoría | Paquetes / Módulos realmente usados | Paquetes presentes sin uso en código (oportunidad de recorte) |
|---|---|---|
| **Render y Visuales** | `com.unity.render-pipelines.universal` (`17.3.0`), `com.unity.2d.sprite` (`1.0.0`), `particlesystem` | `2d.animation`, `2d.aseprite`, `2d.psdimporter`, `2d.spriteshape`, `2d.tilemap`, `2d.tilemap.extras`, `timeline` |
| **UI e Input** | `com.unity.ugui` (`2.0.0`, incluye TextMeshPro), `com.unity.inputsystem` (`1.20.0`), `physics2d` (solo `Physics2DRaycaster`) | `uielements` (en runtime), `vectorgraphics`, `accessibility` |
| **Audio y Red Local** | `audio`, `unitywebrequest`, `unitywebrequestaudio` (`MusicFolderPlayer` carga `file://`) | `com.unity.multiplayer.center`, `unityanalytics`, `unitywebrequestwww`/`texture`/`assetbundle` |
| **Datos, Tooling y C#** | `jsonserialize`, `System.*` (`IO`, `Linq`, `Security.Cryptography`, `Globalization`, `Text`), `UnityEditor` | `com.unity.test-framework` (`1.6.0` sin tests propios), `com.unity.collab-proxy`, módulos 3D (`terrain`, `xr`, `vr`, `vehicles`, `cloth`) |

**Recomendación técnica:** Si se desea reducir el tamaño de build e importación, pueden auditarse y retirarse paquetes sin referencias (`2d.aseprite`, `2d.psdimporter`, `2d.spriteshape`, `2d.tilemap*`, `timeline`, `multiplayer.center`).

---

## 2. Dependencias Externas y de Carga Dinámica (`Resources` / Disco)

| Recurso | Ruta fija | Criticidad |
|---|---|---|
| **Catálogo maestro** | `Assets/Resources/BouncyBallySettings.asset` | **Crítica** (si falta, falla `GameManager.Awake`). |
| **Bolas extra** | `Assets/Resources/ExtraBalls/*.asset` (`11` bolas) | **Alta** (cargadas en `BallSpawner` y carga de guardado). |
| **Fuente UI por código** | `Assets/TextMesh Pro/Resources/Fonts & Materials/Roboto-Bold SDF.asset` | **Media** (tiene fallback a `TMP_Settings.defaultFontAsset`). |
| **Música externa** | `<Proyecto>/Music` (Editor) / `persistentDataPath/Music` (Build) | **Baja** (solo audio ambiental opcional). |
| **Guardado** | `Application.persistentDataPath/bouncybally_save.json` | **Alta** (progreso del jugador). |
| **Herramienta offline** | `Tools/excel_sync.py` ↔ `DataExports/BouncyBally_{Skills,Goals}.xlsx` | **Media** (flujo de diseño/balance fuera de Unity). |

---

## 3. Matriz de Portabilidad (PC Actual vs. WebGL / Móvil)

| Aspecto | PC (Windows/Linux/Mac) | WebGL | Android / iOS |
|---|---|---|---|
| **Guardado JSON (`System.IO.File`)** | Funcional | Requiere `Application.ExternalEval` / IndexedDB sync explícito | Funcional en `persistentDataPath` |
| **`MusicFolderPlayer` (`Directory.GetFiles`, `file://`, `MP3`)** | Funcional (con posibles diferencias de códec MP3 en Linux) | **Incompatible** (sin acceso a sistema de archivos local ni `OpenURL` a carpetas) | **Limitado** (requiere permisos de almacenamiento y carpeta local sandboxed) |
| **Input (`Keyboard.current` `1..4`/`Escape` + clic derecho)** | Nativo y completo | Funcional | Requiere controles táctiles dedicados (el juego ya posee botones equivalentes en HUD) |
| **URP 2D + `Light2D` (`MaxActiveLights = 24`)** | Óptimo (`1920x1080`, SMAA) | Vigilar `m_MaxLightRenderTextureCount` (`16`) y fill-rate | Viable reduciendo `particleBudget` (`900`) y SMAA |

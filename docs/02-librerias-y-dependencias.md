# 02. Librerías, Paquetes y Dependencias

> **Versión:** Exhaustiva | [Ver síntesis Ejecutiva + Técnica](ejecutivo-tecnico/02-librerias-y-dependencias.md) | [Volver al Índice](README.md)

---

## 1. Configuración de Ensamblados (`.asmdef`) y Compilación

- **Definiciones de ensamblado (`.asmdef`):** **0** encontradas en `Assets/` (tampoco existen `.asmref`).
- **Ensamblados generados por Unity** (verificables en raíz como `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj`):
  - **`Assembly-CSharp`:** Agrupa los **43 scripts de runtime** bajo `Assets/Scripts/`.
  - **`Assembly-CSharp-Editor`:** Agrupa los **2 scripts de editor** bajo `Assets/Editor/` y referencia al ensamblado runtime.
- **Espacios de nombres (`namespace`):** Ninguno de los 45 scripts propios declara un `namespace`. Todas las clases, interfaces, structs y enums del proyecto residen en el **espacio de nombres global**.

---

## 2. Inventario de `Packages/manifest.json`

### 2.1 Paquetes de Características y Tooling
| Paquete UPM (`Packages/manifest.json`) | Versión | Uso real en BouncyBally |
|---|---:|---|
| `com.unity.render-pipelines.universal` | `17.3.0` | **Activo (Core):** Pipeline URP (`UniversalRP.asset`, `Renderer2D.asset`), luces `Light2D` (`BallVisualEffects`, `GaltonEffects`, escena) y post-procesado `Volume` (`Bloom`, `ChromaticAberration`, `LensDistortion`, `Vignette`). |
| `com.unity.inputsystem` | `1.20.0` | **Activo (Core):** `activeInputHandler: 1`, `InputSystemUIInputModule` en `EventSystem`, lectura directa de `Keyboard.current` / `Mouse.current` en `GamePresentation` y `Pin`. |
| `com.unity.ugui` | `2.0.0` | **Activo (Core):** Toda la interfaz Canvas (`Button`, `Image`, `Slider`, `ScrollRect`, `RectMask2D`, `MaskableGraphic`, `EventSystem`, `TextMeshPro`). |
| `com.unity.2d.sprite` | `1.0.0` | **Activo:** Soporte de `Sprite`, `SpriteRenderer` y sprites UI (`Assets/Art/UI/`). |
| `com.unity.pipeline` | `1.1.0` | Herramienta CLI de inspección/control de Unity (`com.unity.pipeline`), añadida al manifiesto sin dependencias desde scripts propios. |
| `com.unity.ide.rider` | `3.0.40` | Soporte de IDE (JetBrains Rider) en desarrollo. |
| `com.unity.ide.visualstudio` | `2.0.26` | Soporte de IDE (Visual Studio / VS Code) en desarrollo. |
| `com.unity.test-framework` | `1.6.0` | Presente por plantilla; **sin tests propios** detectados en `Assets/`. |
| `com.unity.2d.animation` | `13.0.6` | Paquete de plantilla 2D URP; **sin uso directo en scripts propios**. |
| `com.unity.2d.aseprite` | `3.0.2` | Paquete de plantilla 2D URP; no hay archivos `.aseprite` en `Assets/`. |
| `com.unity.2d.psdimporter` | `12.0.2` | Paquete de plantilla 2D URP; no hay archivos `.psb`/`.psd` en `Assets/`. |
| `com.unity.2d.spriteshape` | `13.0.0` | Paquete de plantilla 2D URP; **sin uso en scripts propios**. |
| `com.unity.2d.tilemap` | `1.0.0` | Paquete de plantilla 2D URP; **sin uso en scripts propios**. |
| `com.unity.2d.tilemap.extras` | `6.0.3` | Paquete de plantilla 2D URP; **sin uso en scripts propios**. |
| `com.unity.2d.tooling` | `1.0.4` | Paquete de plantilla 2D URP. |
| `com.unity.collab-proxy` | `2.13.6` | Unity Version Control / PlasticSCM (existe carpeta `.plastic/` e `ignore.conf` en raíz). |
| `com.unity.multiplayer.center` | `1.0.1` | Presente por plantilla; proyecto estrictamente single-player offline. |
| `com.unity.timeline` | `1.8.13` | Presente por plantilla; **sin uso en scripts propios**. |

### 2.2 Módulos Integrados (`com.unity.modules.*`, todos `1.0.0`)
- **Utilizados en código/escena:** `audio` (`AudioSource`, `AudioClip`, `AudioListener`), `imgui` (`GaltonEditorWindow`, `BallDefinitionInspector`), `jsonserialize` (`JsonUtility`), `particlesystem` (`ParticleSystem` en `GaltonEffects`), `physics2d` (`CircleCollider2D` trigger en `Pin.prefab` + `Physics2DRaycaster` en `Main Camera`), `ui`, `unitywebrequest` y `unitywebrequestaudio` (`UnityWebRequestMultimedia` + `DownloadHandlerAudioClip` en `MusicFolderPlayer`).
- **Presentes por defecto sin uso en scripts propios:** `accessibility`, `adaptiveperformance`, `ai`, `androidjni`, `animation`, `assetbundle`, `cloth`, `director`, `imageconversion`, `physics` (3D), `screencapture`, `terrain`, `terrainphysics`, `tilemap`, `uielements`, `umbra`, `unityanalytics`, `unitywebrequestassetbundle`, `unitywebrequesttexture`, `unitywebrequestwww`, `vectorgraphics`, `vehicles`, `video`, `vr`, `wind`, `xr`.

---

## 3. Tabla Cruzada Completa de `using` / Librerías y Scripts

La siguiente tabla cruza los **20 namespaces `using`** extraídos exactamente de los **45 archivos `.cs`** del proyecto:

| Librería / Paquete / Namespace | Versión | Tipo | Scripts donde se usa (`using`) | Para qué se utiliza exactamente |
|---|---|---|---|---|
| `System` | .NET / BCL (Unity 6000.3) | Nativa C# | **22 scripts:** `GaltonEditorWindow`, `GaltonSceneBuilder`, `MusicFolderPlayer`, `SoundManager`, `BallBase`, `BallBehaviour`, `BallSpawner`, `GaltonBoard`, `Pin`, `PinModuleInventory`, `GameManager`, `SaveSystem`, `ProgressionSystem`, `RewardCollection`, `SkillDefinition`, `BatchConfigurationUI`, `GamblingPanel`, `GamePresentation`, `OptionsUI`, `ProgressionUI`, `UIButtonMotion`, `UIDragArea`, `UIHoldRepeater`, `GaltonColors` *(24 archivos)* | Tipos base (`Math`, `Action`, `Array`, `DateTime`, `Uri`, `StringComparer`, `Exception`), atributo `[Serializable]`, conversión numérica. |
| `System.Collections` | .NET / BCL | Nativa C# | **6 scripts:** `MusicFolderPlayer`, `BallBase`, `BallBehaviour`, `BallController`, `BallSpawner`, `GamblingPanel`, `ProgressionUI` *(7 archivos)* | Interfaz `IEnumerator` para corrutinas de movimiento de bolas, spawn escalonado, carga asíncrona de música, giro de ruleta y apertura de cápsulas. |
| `System.Collections.Generic` | .NET / BCL | Nativa C# | **19 scripts:** `GaltonEditorWindow`, `GaltonSceneBuilder`, `MusicFolderPlayer`, `SoundManager`, `BallBase`, `BallBehaviour`, `BallController`, `BallSpawner`, `GaltonBoard`, `Pin`, `PinModuleInventory`, `GameManager`, `SaveSystem`, `ProgressionSystem`, `RewardCollection`, `SkillDefinition`, `SkillTreeController`, `BatchConfigurationUI`, `DistributionChart`, `GamePresentation`, `PinWorkshopUI`, `ProgressionUI`, `SkillTreeLines` *(23 archivos)* | Colecciones tipadas (`List<T>`, `Dictionary<K,V>`, `HashSet<T>`, `Queue<T>`, `IReadOnlyList<T>`). |
| `System.Globalization` | .NET / BCL | Nativa C# | **1 script:** `GameManager` (`GaltonNumbers`) | `CultureInfo.InvariantCulture` al formatear notación científica (`"0.##E+0"`) y separadores decimales en `GaltonNumbers.Format`. |
| `System.IO` | .NET / BCL | Nativa C# | **4 scripts:** `GaltonEditorWindow`, `GaltonSceneBuilder`, `MusicFolderPlayer`, `SaveSystem` | Operaciones de archivos/directorios: lectura y escritura JSON de guardado (`File`, `Path`, `Directory`), escaneo recursivo de pistas de música y gestión de rutas de assets en Editor. |
| `System.Linq` | .NET / BCL | Nativa C# | **5 scripts:** `GaltonEditorWindow`, `GaltonSceneBuilder`, `GameManager`, `ProgressionSystem`, `SkillDefinition` | Consultas declarativas (`All`, `Any`, `Count`, `Sum`, `FirstOrDefault`, `Where`, `Select`, `OrderBy`). |
| `System.Text` | .NET / BCL | Nativa C# | **1 script:** `SkillDefinition` | `StringBuilder` para ensamblar la descripción multi-línea de `Details(...)`. |
| `UnityEngine` | `6000.3.24f1` | Unity Engine Core | **45 scripts** (todos los `.cs` del proyecto; `GaltonEditorWindow` y `GaltonSceneBuilder` junto a `UnityEditor`) | `MonoBehaviour`, `ScriptableObject`, `GameObject`, `Transform`, `RectTransform`, `Camera`, `Sprite`, `SpriteRenderer`, `TrailRenderer`, `ParticleSystem`, `AudioSource`, `AudioClip`, `PlayerPrefs`, `JsonUtility`, `Resources`, `Mathf`, `Random`, `Time`, `Coroutine`, `WaitForSeconds`, `Color`, `Application`. |
| `UnityEngine.Serialization` | `6000.3.24f1` | Unity Engine Core | **3 scripts:** `BouncyBallySettings`, `PinWorkshopUI`, `ProgressionUI` | Atributo `[FormerlySerializedAs(...)]` para mantener compatibilidad con `.asset` y escenas tras renombrar campos (`capsules`→`gachas`, `capsulesButton`→`gachaButton`). |
| `UnityEngine.Scripting.APIUpdating` | `6000.3.24f1` | Unity Engine Core | **1 script:** `GachaDefinition` | Atributo `[MovedFrom(...)]` para migrar archivos `.asset` serializados desde la antigua clase `CapsuleDefinition` a `GachaDefinition`. |
| `UnityEngine.SceneManagement` | `6000.3.24f1` | Unity Engine Core | **1 script (Editor):** `GaltonSceneBuilder` | `SceneManager.GetActiveScene()` para marcar la escena como modificada al sincronizar catálogos y nodos. |
| `UnityEngine.Networking` | `1.0.0` (`modules.unitywebrequest*`) | Unity Module | **1 script:** `MusicFolderPlayer` | `UnityWebRequest`, `UnityWebRequestMultimedia.GetAudioClip` y `DownloadHandlerAudioClip` para cargar pistas locales `.mp3`/`.ogg`/`.wav` en runtime. |
| `UnityEngine.UI` (`com.unity.ugui`) | `2.0.0` | Unity Package | **15 scripts:** `GaltonSceneBuilder`, `SkillTreeController`, `BallBatchCard`, `BatchConfigurationUI`, `DistributionChart`, `GaltonTheme`, `GamblingPanel`, `GamePresentation`, `OptionsUI`, `PinWorkshopUI`, `ProgressionUI`, `RouletteWheel`, `SkillNodeUI`, `SkillTreeLines`, `UIButtonMotion`, `UIListRow` *(16 archivos)* | Controles uGUI (`Button`, `Image`, `Slider`, `ScrollRect`, `RectMask2D`, `LayoutRebuilder`), gráficos procedurales (`MaskableGraphic`, `VertexHelper`, `UIVertex`) y `Canvas.ForceUpdateCanvases`. |
| `UnityEngine.EventSystems` | `2.0.0` (`com.unity.ugui`) | Unity Package | **6 scripts:** `Pin`, `GamePresentation`, `SkillNodeUI`, `UIButtonMotion`, `UIDragArea`, `UIHoldRepeater` | Interfaces de puntero/arrastre/scroll (`IPointerClickHandler`, `IPointerEnterHandler`, `IPointerExitHandler`, `IPointerDownHandler`, `IPointerUpHandler`, `IInitializePotentialDragHandler`, `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IScrollHandler`, `PointerEventData`, `EventSystem`). |
| `TMPro` (`com.unity.ugui`) | `2.0.0` (assets en `Assets/TextMesh Pro/`) | Unity Package | **16 scripts:** `GaltonSceneBuilder`, `Pin`, `SlotView`, `GameManager`, `SkillTreeController`, `BallBatchCard`, `BatchConfigurationUI`, `DistributionChart`, `GaltonTheme`, `GamblingPanel`, `GamePresentation`, `OptionsUI`, `PinWorkshopUI`, `ProgressionUI`, `SkillNodeUI`, `UIListRow`, `GaltonEffects` *(17 archivos)* | Textos UI y mundo (`TMP_Text`, `TextMeshPro`, `TMP_InputField`, `TMP_FontAsset`, `TMP_Settings`, `TextAlignmentOptions`, `TextWrappingModes`, `TextOverflowModes`). |
| `UnityEngine.InputSystem` (`com.unity.inputsystem`) | `1.20.0` | Unity Package | **2 scripts:** `Pin`, `GamePresentation` | Lectura de `Keyboard.current` (teclas `1..4`, `Escape`, `Shift`, `Ctrl`) y `Mouse.current` (`rightButton`) cuando `ENABLE_INPUT_SYSTEM` está activo. |
| `UnityEngine.Rendering` | `17.3.0` (`com.unity.render-pipelines.universal` + Core) | Unity Package | **1 script:** `GaltonEffects` | `RenderPipelineManager` (`beginCameraRendering` / `endCameraRendering`) y `ScriptableRenderContext` para aplicar/restaurar camera shake en URP, además de `Volume`. |
| `UnityEngine.Rendering.Universal` (`com.unity.render-pipelines.universal`) | `17.3.0` | Unity Package | **2 scripts:** `BallVisualEffects`, `GaltonEffects` | `Light2D` (luces puntuales de bolas, impactos y pool de flashes) y overrides de post-proceso URP (`Bloom`, `ChromaticAberration`, `LensDistortion`, `Vignette`). |
| `UnityEditor` | `6000.3.24f1` | Unity Editor API | **2 scripts (Editor):** `GaltonEditorWindow` (incluye `BallDefinitionInspector`), `GaltonSceneBuilder` (+ `#if UNITY_EDITOR` en `OptionsUI`, `GamePresentation`, `MusicFolderPlayer`) | Inspectores personalizados, `EditorWindow`, `AssetDatabase`, `SerializedObject`/`SerializedProperty`, `Undo`, `Handles`, `AnimationUtility`, `EditorUtility.OpenFolderPanel`. |
| `UnityEditor.SceneManagement` | `6000.3.24f1` | Unity Editor API | **1 script (Editor):** `GaltonSceneBuilder` | `EditorSceneManager.MarkSceneDirty` para marcar cambios de escena tras sincronizar. |

> **Nota sobre `UI` y `TMP` en Unity 6:** En Unity `6000.3`, `TextMeshPro` está integrado dentro del paquete `com.unity.ugui` (`2.0.0`), aunque el proyecto conserva fuentes, shaders y `TMP Settings.asset` en `Assets/TextMesh Pro/`.

---

## 4. Dependencias de Carga Dinámica (`Resources.Load` y Rutas Fijas)

| Recurso / Ruta | Script que lo carga | Propósito | Riesgo si falta o se renombra |
|---|---|---|---|
| `"BouncyBallySettings"` (`Assets/Resources/BouncyBallySettings.asset`) | `BouncyBallySettings.Current`, `GaltonEditorWindow`, `GaltonSceneBuilder` | Catálogo maestro y balance global de todo el juego. | Falla silenciosa / `NullReferenceException` en `GameManager.Awake()` y acceso repetido a `Resources.Load` si `current == null`. |
| `"ExtraBalls"` (`Assets/Resources/ExtraBalls/*.asset`) | `BallSpawner.Balls`, `GameManager.ResolveBall` | Carga automática de las 11 `BallDefinition` adicionales al catálogo de `SkillTreeController`. | Los tipos de bola extra desaparecen en runtime o fallan al resolver claves en partidas guardadas. |
| `"Fonts & Materials/Roboto-Bold SDF"` (`Assets/TextMesh Pro/Resources/...`) | `GaltonTheme.Font` | Fuente predeterminada para textos flotantes si `floatingFont` es `null`. | Cae a `TMP_Settings.defaultFontAsset`. |
| `<RaízProyecto>/Music` (Editor) / `Application.persistentDataPath/Music` (Build) | `MusicFolderPlayer.DefaultFolder()` | Carpeta predeterminada de música externa (`.mp3`, `.ogg`, `.wav`). | Si está vacía, se crea automáticamente y muestra estado `"No music files found..."`. |
| `Application.persistentDataPath/bouncybally_save.json` | `SaveSystem.SaveFilePath` | Archivo JSON de partida guardada (y `.tmp` temporal). | Sin archivo previo, el juego inicia una partida limpia nueva. |
| Shader `"Sprites/Default"` | `BallVisualEffects.Awake()` | Material de respaldo para halo y estela de bolas si el renderer usa otro shader. | Sin riesgo habitual al ser shader integrado de Unity. |

---

## 5. Dependencias Auxiliares y Assets de Terceros en Raíz

| Elemento | Tipo | Relación con el código Unity |
|---|---|---|
| [`Tools/excel_sync.py`](../Tools/excel_sync.py) | Script Python 3.12 (stdlib puro: `zipfile`, `xml.etree.ElementTree`) | Exporta e importa de forma bidireccional los `.asset` de `Assets/Skills/` y `Assets/Goals/` en archivos `.xlsx`. Mantiene sincronizado un mapeo espejo de los enums `SkillEffect` y `ChallengeMetric`. |
| `Assets/TextMesh Pro/` | Recursos estándar de TextMeshPro | Provee `LiberationSans SDF`, `Roboto-Bold SDF`, shaders SDF para URP/Built-in y `EmojiOne`. |
| `Music/` | Archivos `.mp3` locales | Pistas externas reproducidas en el Editor por `MusicFolderPlayer` (en builds se busca `persistentDataPath/Music` salvo que el jugador elija otra carpeta). |

# 01. Arquitectura y Enfoques Técnicos

> **Versión:** Exhaustiva | [Ver síntesis Ejecutiva + Técnica](ejecutivo-tecnico/01-arquitectura-y-metodos.md) | [Volver al Índice](README.md)

---

## 1. Visión Arquitectónica General

**BouncyBally** adopta una arquitectura **data-driven centrada en `ScriptableObject`** acoplada a un conjunto compacto de **controladores de escena (`MonoBehaviour`) coordinados por Singleton + Mediator + Eventos C# (`Action`)**, sin ensamblados separados (`.asmdef`) ni espacios de nombres explícitos (`namespace`).

La lógica de dominio (economía, árbol de habilidades, inventario de pines, metas, gacha, estado de tandas) reside en los módulos `Economy/`, `Board/`, `Balls/`, `Progression/` y `Skills/`, mientras que la presentación visual, el enrutamiento modal y el sonido se concentran en `UI/`, `Visuals/` y `Audio/`, inicializándose en orden determinista mediante `[DefaultExecutionOrder]`.

```mermaid
flowchart TD
    subgraph Config["Capa de Datos (ScriptableObjects)"]
        Settings["BouncyBallySettings (Resources)"]
        BallsSO["BallDefinition (12) + BallBehaviour (11)"]
        SkillsSO["SkillDefinition (107) + SkillAction"]
        ProgSO["PinModifierDefinition (16), BatchEffect (3), Goal (37), Gacha (6), Reward (32)"]
        ColorsSO["GaltonColors"]
    end

    subgraph Core["Núcleo de Dominio y Estado"]
        GM["GameManager (-200) [Singleton / Facade]"]
        Tree["SkillTreeController [Singleton]"]
        Board["GaltonBoard (-100)"]
        Inv["PinModuleInventory"]
        Prog["ProgressionSystem"]
        Coll["RewardCollection"]
        Plans["BallPlans (static)"]
        Save["SaveSystem [Singleton / Memento]"]
    end

    subgraph Sim["Simulación Cinemática y Entidades"]
        Spawner["BallSpawner + BallBatchState (5)"]
        BallCtrl["BallController + BallBase"]
        PinEnt["Pin (instanciados)"]
        SlotEnt["SlotView (9 en escena)"]
    end

    subgraph View["Presentación, Audio y VFX"]
        Pres["GamePresentation (+200) [Mediator / Singleton]"]
        UIPanels["BallBatchCard, BatchConfigurationUI, PinWorkshopUI, ProgressionUI, GamblingPanel, OptionsUI"]
        CustomUI["SkillNodeUI, SkillTreeLines, UIDragArea, DistributionChart, RouletteWheel, UIButtonMotion"]
        VFX["GaltonEffects + BallVisualEffects + GaltonTheme"]
        Audio["SoundManager [Singleton] + MusicFolderPlayer"]
    end

    Config --> Core
    Config --> Sim
    GM --> Prog
    GM --> Coll
    GM --> Inv
    GM --> Tree
    GM --> Board
    Spawner --> Board
    Spawner --> GM
    Spawner --> Tree
    Spawner --> BallCtrl
    BallCtrl --> PinEnt
    BallCtrl --> SlotEnt
    BallCtrl --> GM
    BallCtrl --> VFX
    BallCtrl --> Audio
    Pres --> UIPanels
    Pres --> GM
    Pres --> Spawner
    Pres --> Save
    UIPanels --> CustomUI
    Save --> Core
    Save --> Spawner
```

---

## 2. Patrones de Diseño Identificados en el Código Real

| Patrón | Implementación exacta (rutas) | Qué hace y por qué se eligió así |
|---|---|---|
| **Singleton de Escena** | [`GameManager.cs`](../Assets/Scripts/Economy/GameManager.cs), [`SkillTreeController.cs`](../Assets/Scripts/Skills/SkillTreeController.cs), [`GamePresentation.cs`](../Assets/Scripts/UI/GamePresentation.cs), [`GamblingPanel.cs`](../Assets/Scripts/UI/GamblingPanel.cs), [`SoundManager.cs`](../Assets/Scripts/Audio/SoundManager.cs), [`SaveSystem.cs`](../Assets/Scripts/Economy/SaveSystem.cs) | Expone acceso estático `Instance` dentro de la escena única (`Mayne.unity`) para simplificar referencias desde prefabs instanciados en runtime (`BallController`, `Pin`, `BallBehaviour`) sin cablear cada instancia. |
| **Mediator** | [`GamePresentation.cs`](../Assets/Scripts/UI/GamePresentation.cs) | Centraliza la coordinación entre los 6 paneles UI (`SkillTreeController`, `PinWorkshopUI`, `ProgressionUI`, `BatchConfigurationUI`, `OptionsUI`, ventana de Prestigio), garantiza exclusividad modal, controla `Time.timeScale` (`0`/`1`) y adjunta/inicializa `SaveSystem`. |
| **Facade + Autoridad de Economía** | [`GameManager.cs`](../Assets/Scripts/Economy/GameManager.cs) | Unifica el balance de dinero, ventana móvil de ingresos/min, cálculo de stats por tipo de bola, validación y aplicación de skills, recompensas Gacha y Prestigio. Evita que la UI y los spawners calculen multiplicadores globales por su cuenta. |
| **Observer (Eventos C# `Action`)** | `MoneyChanged`, `ProgressChanged` (`GameManager`), `Changed` (`GaltonBoard`, `PinModuleInventory`, `ProgressionSystem`, `RewardCollection`, `BallPlans`), `ConfigurationChanged`/`BatchCompleted`/`BallLanded`/`Launched` (`BallSpawner`), `VisualChanged` (`BallBase`), `ZoomChanged` (`UIDragArea`), `StateChanged` (`MusicFolderPlayer`), `BackRequested` (`OptionsUI`), `SaveStateChanged` (`SaveSystem`) | Desacopla mutaciones de estado de su representación visual y del sistema de autoguardado. `ProgressionSystem` y `RewardCollection` además iteran `GetInvocationList()` con `try/catch` individual para aislar fallos de listeners. **No se usan `UnityEvent` en escena (`0` `m_PersistentCalls` en `Mayne.unity`).** |
| **Strategy Polimórfica vía `ScriptableObject`** | [`BallBehaviour.cs`](../Assets/Scripts/Balls/BallBehaviour.cs) + 11 subclases en `Assets/Scripts/Balls/Behaviors/`; [`SkillAction.cs`](../Assets/Scripts/Skills/SkillAction.cs) | Sustituye la herencia de `MonoBehaviour` por estrategias compartidas en assets `.asset`, permitiendo que **los 12 prefabs de bola sean idénticos en componentes** y diferenciando su comportamiento (`OnSetup`, `RollContacts`, `OverrideDirection`, `OnPinContact`, `ResolveLanding`, VFX) sin duplicar código. |
| **Flyweight / Data-Driven SO** | [`BallDefinition.cs`](../Assets/Scripts/Balls/BallDefinition.cs), [`SkillDefinition.cs`](../Assets/Scripts/Skills/SkillDefinition.cs), [`PinModifierDefinition.cs`](../Assets/Scripts/Progression/PinModifierDefinition.cs), [`BatchEffectDefinition.cs`](../Assets/Scripts/Progression/BatchEffectDefinition.cs), [`ChallengeDefinition.cs`](../Assets/Scripts/Progression/ChallengeDefinition.cs), [`GachaDefinition.cs`](../Assets/Scripts/Progression/GachaDefinition.cs), [`RewardDefinition.cs`](../Assets/Scripts/Progression/RewardDefinition.cs), [`GaltonColors.cs`](../Assets/Scripts/Visuals/GaltonColors.cs) | Separa configuración de balance/contenido (200+ assets editables desde `GaltonEditorWindow` o `Tools/excel_sync.py`) de la lógica de ejecución. |
| **Service Locator estático** | [`BouncyBallySettings.cs`](../Assets/Scripts/Progression/BouncyBallySettings.cs) (`Current`) | Carga bajo demanda `Assets/Resources/BouncyBallySettings.asset` para proveer catálogos y parámetros globales sin depender de referencias de Inspector en cada script. |
| **Finite State Machine (C# Puro)** | [`BallBatchState.cs`](../Assets/Scripts/Balls/BallBatchState.cs) | Máquina de estados pura (`Ready` → `Dropping` → `CoolingDown` → `Ready`) desacoplada de `MonoBehaviour`, con soporte de recarga en vuelo (`rechargeDuringFlight`). |
| **Object Pooling + Presupuestos** | [`GaltonEffects.cs`](../Assets/Scripts/Visuals/GaltonEffects.cs) (`LabelState[32]`, `FlashState[10]`, `RingState[12]`, `ParticleLimit`), [`BallVisualEffects.cs`](../Assets/Scripts/Visuals/BallVisualEffects.cs) (`MaxActiveLights = 24`) | Evita instanciación/destrucción de textos TMP, luces `Light2D` y ondas de choque durante lluvia intensa de bolas, aplicando evicción por prioridad y presupuestos por frame. *(Nota: las propias bolas y pines NO usan pooling).* |
| **Memento (Save / Restore)** | [`SaveSystem.cs`](../Assets/Scripts/Economy/SaveSystem.cs) (`GameSaveData`) + `ExportSaveState`/`ImportSaveState` en `GameManager`, `GaltonBoard`, `PinModuleInventory`, `SkillTreeController`, `BallSpawner`, `ProgressionSystem`, `RewardCollection` | Cada dominio serializa y reconstruye su estado interno en un DTO único (`GameSaveData`) siguiendo un orden determinista de dependencias al cargar. |
| **Mutación Diferida de Layout** | [`GaltonBoard.cs`](../Assets/Scripts/Board/GaltonBoard.cs) (`RequestExpansion` / `ApplyPendingExpansion`) | Permite comprar filas nuevas (`BoardRows`) en cualquier momento sin deformar las coordenadas del tablero mientras hay bolas viajando (`pendingBalls > 0`). |
| **Generación Procedural** | [`GaltonTheme.cs`](../Assets/Scripts/UI/GaltonTheme.cs), [`RouletteWheel.cs`](../Assets/Scripts/UI/RouletteWheel.cs), [`SkillTreeLines.cs`](../Assets/Scripts/UI/SkillTreeLines.cs), [`DistributionChart.cs`](../Assets/Scripts/UI/DistributionChart.cs), [`SoundManager.cs`](../Assets/Scripts/Audio/SoundManager.cs), clonación dinámica en `PinWorkshopUI` / `ProgressionUI` | Genera geometría UI (`VertexHelper`), sprites SDF en memoria (`Glow`, `Disc`, `Card`), PCM de audio y filas adicionales de UI en runtime sin depender de recursos artísticos externos ni sincronización manual de escenas. |

```mermaid
classDiagram
    class ScriptableObject
    class BallBehaviour {
        <<abstract>>
        +float speedFactor
        +float sizeFactor
        +float bounceFactor
        +double flatPinBonus
        +double pinBonusFactor
        +double rewardFactor
        +bool randomOnly
        +float appearanceChance
        +OnSetup(BallBase)
        +OverrideDirection(int, bool) bool
        +RollContacts(BallBase) int
        +ModifyPinBonus(double, BallBase) double
        +ModifyReward(double, BallBase) double
        +OnPinContact(BallBase, Pin, int)
        +ResolveLanding(BallBase, BallController, Action~double~) IEnumerator
    }
    class BasketBallBehaviour
    class BeachBallBehaviour
    class ChemicalBallBehaviour {
        +int chemicalEveryContacts
        +double chemicalBonus
    }
    class ConstructorBallBehaviour {
        +int plansPerLanding
    }
    class GamblerBallBehaviour
    class GhostBallBehaviour
    class GoldenBallBehaviour
    class MarbleBallBehaviour {
        +float speedVariation
        +double raceWinnerFactor
    }
    class SteelBallBehaviour
    class StickyBallBehaviour {
        +int contacts
        +float repeatContactChance
    }
    class TrickBallBehaviour {
        +bool firstBounceRight
    }
    class BallDefinition {
        -BallBehaviour customBehavior
        -BallRule rule
        -BallController prefab
    }
    class SkillAction {
        <<abstract>>
        +CanApply(GameManager, SkillDefinition) bool
        +Apply(GameManager, SkillDefinition)*
    }

    ScriptableObject <|-- BallBehaviour
    ScriptableObject <|-- BallDefinition
    ScriptableObject <|-- SkillAction
    BallDefinition --> BallBehaviour : delega estrategia
    BallBehaviour <|-- BasketBallBehaviour
    BallBehaviour <|-- BeachBallBehaviour
    BallBehaviour <|-- ChemicalBallBehaviour
    BallBehaviour <|-- ConstructorBallBehaviour
    BallBehaviour <|-- GamblerBallBehaviour
    BallBehaviour <|-- GhostBallBehaviour
    BallBehaviour <|-- GoldenBallBehaviour
    BallBehaviour <|-- MarbleBallBehaviour
    BallBehaviour <|-- SteelBallBehaviour
    BallBehaviour <|-- StickyBallBehaviour
    BallBehaviour <|-- TrickBallBehaviour
```

---

## 3. Enfoques Técnicos por Subsistema

### 3.1 Física y Movimiento de Bolas (Cinemático por Corrutinas, sin Box2D)
- **Cómo está implementado:** Ninguno de los 12 prefabs de bola en `Assets/Prefab/` ni `Assets/Prefab/Pin.prefab` posee `Rigidbody2D` ni `PhysicsMaterial2D`. En su lugar, [`BallController`](../Assets/Scripts/Balls/BallController.cs) ejecuta las corrutinas `Traverse()` y `MoveTo(target, bounce)` dentro del bucle `Update` (`yield return null` usando `Time.deltaTime`):
  - **Caída inicial:** Interpolación acelerada `gravityT = 0.12f * t + 0.88f * t * t` desde fuera del borde superior de cámara (`GaltonBoard.GetSpawnPosition`) hasta el pin `(0, 0)`.
  - **Entre pines y hacia slots:** Curva de Bézier cuadrática `Lerp(Lerp(start, control, t), Lerp(control, target, t), t)` con punto de control elevado `Vector3.up * bounceHeight`.
  - **Dónde sí aparece `Physics2D`:** `Pin.prefab` contiene un `CircleCollider2D` configurado con `m_IsTrigger = 1` y `m_Radius = 1.2`. Su único propósito es responder a `Physics2DRaycaster` en `Main Camera` para habilitar `IPointerClickHandler`, `IPointerEnterHandler` e `IPointerExitHandler` en `Pin.cs`.
- **Por qué encaja en este juego:** Un tablero de Galton incremental con hasta `250` bolas simultáneas (`maxActiveBalls`), rebotes múltiples en el mismo pin (`Sticky` + `Bouncy Rage`), duplicaciones en mitad de fila (`Mirror` / `Dupliball`) y probabilidades exactas ajustables (`30%..70%` en `PinTuning` y sesgo `Magnet`) requiere trayectorias **deterministas en columna/fila, sin atascos ni túneles** y fácilmente sincronizables con `Time.timeScale` y duraciones parametrizables. Con Box2D real, decenas de bolas colisionando entre sí alterarían la distribución binomial y provocarían bloqueos físicos.

### 3.2 Entrada de Usuario (New Input System + UI EventSystem)
- **Configuración verificada:** `ProjectSettings/ProjectSettings.asset` establece `activeInputHandler: 1` (New Input System exclusivo). La escena `Mayne.unity` configura `EventSystem` con `InputSystemUIInputModule` apuntando al asset integrado `DefaultInputActions.inputactions` del paquete.
- **Hallazgo relevante:** Existe `Assets/Settings/InputSystem_Actions.inputactions` en `EditorBuildSettings.asset` (`m_configObjects`), pero **no se referencia en ningún script C#, prefab ni escena**.
- **Uso en código:**
  - **Polling directo con compilación condicional:** [`GamePresentation.Update()`](../Assets/Scripts/UI/GamePresentation.cs#L468-L516) y [`Pin.cs`](../Assets/Scripts/Board/Pin.cs#L375-L395) leen `Keyboard.current` (`digit1..4`, `escape`, `Shift`, `Ctrl`) y `Mouse.current` (`rightButton`) bajo `#if ENABLE_INPUT_SYSTEM` con fallback `#elif ENABLE_LEGACY_INPUT_MANAGER`.
  - **Eventos EventSystem:** Puntero 2D en [`Pin.cs`](../Assets/Scripts/Board/Pin.cs), arrastre/zoom de grafo en [`UIDragArea.cs`](../Assets/Scripts/UI/UIDragArea.cs), hold-to-repeat en [`PinWorkshopUI.cs`](../Assets/Scripts/UI/PinWorkshopUI.cs), hover tooltips en [`BatchConfigurationUI.cs`](../Assets/Scripts/UI/BatchConfigurationUI.cs), doble clic en [`SkillNodeUI.cs`](../Assets/Scripts/UI/SkillNodeUI.cs) y resorte en [`UIButtonMotion.cs`](../Assets/Scripts/UI/UIButtonMotion.cs).

### 3.3 Interfaz de Usuario (uGUI, TMP, Gráficos Procedurales y Binding en Runtime)
- **Arquitectura de escena:** Un único `Canvas` en `ScreenSpaceOverlay` (`1600x900`, `MatchWidthOrHeight = 0.5`) con 13 paneles directos y 224 botones equipados con `UIButtonMotion`.
- **Cableado híbrido:** Las referencias visuales a objetos/textos/botones están serializadas en `Mayne.unity` (`[SerializeField]`), mientras que **el 100% de los callbacks interactivos (`onClick`, `onValueChanged`) se enlazan por código** durante `Initialize()`. Además, `PinWorkshopUI` (filas 11–16) y `ProgressionUI` (metas 22–37 y gachas 4–6) clonan filas en runtime desde plantillas de escena para absorber nuevo contenido de `BouncyBallySettings` sin editar `Mayne.unity` manualmente.
- **Gráficos vectoriales propios (`MaskableGraphic`):** [`DistributionChart`](../Assets/Scripts/UI/DistributionChart.cs), [`RouletteWheel`](../Assets/Scripts/UI/RouletteWheel.cs) y [`SkillTreeLines`](../Assets/Scripts/UI/SkillTreeLines.cs) generan sus vértices directamente en `OnPopulateMesh(VertexHelper)` para lograr barras degradadas, rueda de 10 sectores y curvas Bézier animadas con paquetes de pulso.

### 3.4 Renderizado URP 2D, Iluminación y VFX
- **Pipeline:** `UniversalRenderPipelineGlobalSettings` → `UniversalRP.asset` (`Renderer2D.asset`, HDR habilitado, SMAA en `Main Camera`).
- **Iluminación 2D y Post-Proceso:** Escena iluminada por `Global Light 2D` (`0.62`, `#F5EFE6`), punto focal `BoardStage/Board Spotlight` (`0.48`), halos/luces dinámicas por bola en `BallVisualEffects` (límite global de `24` `Light2D` simultáneas para proteger el presupuesto de `Renderer2D`, donde `m_MaxLightRenderTextureCount = 16`), y `Global Volume` (`DefaultVolumeProfile.asset`) modulado en tiempo real por `GaltonEffects.UpdateVolumeBoost` (`Bloom`, `ChromaticAberration`, `LensDistortion`, `Vignette`).
- **Camera Shake no destructivo:** `GaltonEffects` se suscribe a `RenderPipelineManager.beginCameraRendering` / `endCameraRendering` (y `Camera.onPreCull` / `onPostRender` como respaldo Built-in), aplicando un desplazamiento Lissajous justo antes del render y restaurando posición y rotación inmediatamente después. De este modo, las coordenadas mundo consultadas por `GaltonBoard.UpdateLayout()` y `GetSpawnPosition()` nunca se ven contaminadas por el temblor.

### 3.5 Audio (Síntesis Procedural + Reproductor de Carpeta Local)
- **SFX (`SoundManager`):** Aunque expone 16 campos `[SerializeField] AudioClip`, en `Mayne.unity` **todos están en `null`**. `SoundManager` sintetiza bajo demanda y cachea clips mono PCM a `44100 Hz` (`AudioClip.Create` + `SetData`), usando una escala pentatónica de Sol mayor según la fila del pin y limitadores temporales (*throttling* de `35ms`, `45ms` y `15ms`) para evitar saturación sonora cuando decenas de bolas impactan a la vez.
- **Música (`MusicFolderPlayer`):** Carga archivos `.mp3`, `.ogg` y `.wav` desde `<RaízProyecto>/Music` (en Editor) o `persistentDataPath/Music` (en builds) mediante `Directory.GetFiles` y `UnityWebRequestMultimedia.GetAudioClip`, manteniendo historial de 64 pistas y shuffle sin repetición inmediata.

### 3.6 Persistencia (JSON + PlayerPrefs) y Orden de Ejecución
- **Guardado de partida (`SaveSystem`):** Serializa `GameSaveData` (46 campos en JSON legible con `JsonUtility.ToJson(..., true)`) a `Application.persistentDataPath/bouncybally_save.json` mediante archivo temporal `.tmp` + reemplazo. Dispara guardado cada `30s` (autosave), a los `3s` de inactividad tras un evento sucio (*debounce* conectado a 8 eventos de dominio), en `OnApplicationPause(true)` y en `OnApplicationQuit()`.
- **Preferencias de usuario (`PlayerPrefs`):** Almacena únicamente `BB_ReducedMotion`, `BB_SfxVolume`, `BB_MusicVolume`, `BB_MusicFolder` y `BB_MusicShuffle`. *(Existe la constante legada `BouncyBally.ConstructorPlans` en `BallPlans`, pero solo se elimina en `Reset()` y nunca se lee).*
- **Orden de inicialización explícito (`[DefaultExecutionOrder]`):**
  1. `GameManager` (`-200`): inicializa economía, prestigio, `ProgressionSystem` y `RewardCollection`.
  2. `GaltonBoard` (`-100`): lee `BouncyBallySettings.startingRows` y fija dimensiones iniciales.
  3. Orden por defecto (`0`): `BallSpawner`, `SkillTreeController`, `SoundManager`, `MusicFolderPlayer`, `OptionsUI`, `GamblingPanel`, etc.
  4. `GamePresentation` (`+200`): en `Start()` inicializa toda la UI, adjunta `SaveSystem`, carga la partida guardada (`TryLoad`) y muestra el menú principal.

### 3.7 Red e IA
- **Red / Multijugador:** Ninguna (a pesar de que `com.unity.multiplayer.center` y `com.unity.modules.unitywebrequest*` están en `manifest.json`, la red solo se usa localmente con `UnityWebRequestMultimedia` para leer `file://` de la carpeta de música).
- **IA:** Ninguna. La automatización del juego (`Auto Batch` y `Overclock`) responde a temporizadores deterministas en `BallSpawner.Update()`.

---

## 4. Mapa de Comunicación y Acoplamiento entre Sistemas

| Emisor / Origen | Mecanismo de acoplamiento | Destino(s) / Consumidores | Evaluación de acoplamiento |
|---|---|---|---|
| `GameManager` | Eventos C# (`MoneyChanged`, `ProgressChanged`) + Singleton `Instance` | `SkillTreeController`, `PinWorkshopUI`, `ProgressionUI`, `BatchConfigurationUI`, `GamePresentation`, `SaveSystem`, `Pin`, `BallController`, `StickyBallBehaviour` | Centralizado en un Singleton; UI y `Pin` dependen directamente de `GameManager.Instance`. |
| `BallSpawner` | Referencias directas (`board`, `skillTree`), eventos (`ConfigurationChanged`, `BatchCompleted`, `BallLanded`, `Launched`) | `BallController`, `GameManager`, `GaltonBoard`, `GamePresentation`, `ProgressionUI`, `SaveSystem`, `BatchConfigurationUI` | Medio; `BallSpawner` interactúa por contrato público con `GaltonBoard` y `GameManager`. |
| `BallController` / `BallBase` | Eventos (`VisualChanged`), polimorfismo `BallBehaviour`, `GameManager.Instance`, `SoundManager.*` estático | `BallVisualEffects`, `GaltonBoard`, `Pin`, `GaltonEffects`, `SoundManager`, 11 `*BallBehaviour` | Alto hacia estáticos/singletons globales para evitar pasar 5 dependencias en cada spawn. |
| `GamePresentation` | Referencias `[SerializeField]` en `Mayne.unity` + Singleton `Instance` + `SaveSystem` | Todos los subcontroladores UI, `GameManager`, `BallSpawner`, `Pin` | Mediator explícito; concentra el acoplamiento de navegación UI en un solo punto. |
| `GaltonBoard` | Evento `Changed` + `[SerializeField]` (`pinPrefab`, `slotViews`, `colorPalette`) | `Pin`, `SlotView`, `PinWorkshopUI`, `ProgressionUI`, `SaveSystem`, `GaltonEffects` | Bajo hacia la UI (vía `Changed`), acoplado a `GameManager.Instance` en lógica de compras. |
| `PinModuleInventory` / `ProgressionSystem` / `RewardCollection` | Inyección `Initialize(...)` desde `GameManager` + `event Action Changed` | `SaveSystem`, `PinWorkshopUI`, `ProgressionUI`, `GameManager` | Buen desacoplamiento por DI; `PinModuleInventory` consulta `GameManager.Instance.WorkshopUnlocked`. |
| `BallPlans` | Clase estática + `static event Action Changed` | `ConstructorBallBehaviour`, `GameManager`, `PinModuleInventory`, `PinWorkshopUI`, `SaveSystem` | Acoplamiento global estático (mitigado con `[RuntimeInitializeOnLoadMethod]`). |
| `GaltonEffects` / `UIButtonMotion` | Propiedad estática `GaltonEffects.ReducedMotion` | `OptionsUI`, `BallBase`, `BallController`, `BallVisualEffects`, `SlotView`, `BallBatchCard`, `SkillNodeUI`, `SkillTreeLines`, `ProgressionUI`, `GamblingPanel`, `GamePresentation`, `Pin` | Bandera global compartida de fácil lectura sin paso de parámetros. |
| `Editor` (`GaltonEditorWindow`, `GaltonSceneBuilder`) | `SerializedObject` sobre `Mayne.unity` y `BouncyBallySettings.asset` | `SkillTreeController`, `BatchConfigurationUI`, `SkillNodeUI`, `BallDefinition`, `SkillDefinition` | Fuerte dependencia de nombres de campos privados serializados (`choices`, `nodeViews`, `effectChoices`). |

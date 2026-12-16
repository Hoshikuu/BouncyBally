# 03. Mapa Técnico de Módulos y los 45 Scripts

> **Versión:** Ejecutiva + Técnica | [Ver catálogo exhaustivo](../03-referencia-codigo.md) | [Volver al Índice](README.md)

Resumen ejecutivo de los **9 módulos** y **todos los 45 scripts C#** del proyecto (`5.088` LOC), clasificados por tipo, tamaño, rol funcional y principales puntos de riesgo/integración.

---

## 1. Economy (`Assets/Scripts/Economy/` — 2 scripts, 553 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Economy/GameManager.cs`](../../Assets/Scripts/Economy/GameManager.cs) | `MonoBehaviour` (`-200`) + `GaltonNumbers` | 422 | Autoridad de economía, formateo compacto (`K..Qi`), upgrades, Luck, Pulse, Prestigio de 4 requisitos y escalado de costes. | `Settings`/`Collection`/`Progression` sin null-checks en `Awake`. |
| [`Assets/Scripts/Economy/SaveSystem.cs`](../../Assets/Scripts/Economy/SaveSystem.cs) | `MonoBehaviour` + DTOs | 131 | Autosave `30s`, debounce `3s`, JSON en `persistentDataPath` y carga en 8 pasos. | Escritura `.tmp` + `Delete`/`Move`; `version = 1` sin migrador; escribe cada `30s` aunque no haya cambios. |

---

## 2. Board (`Assets/Scripts/Board/` — 4 scripts, 492 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Board/GaltonBoard.cs`](../../Assets/Scripts/Board/GaltonBoard.cs) | `MonoBehaviour` (`-100`) | 165 | Pirámide de pines (`3..8` filas), encuadre de cámara, multiplicadores y expansión diferida. | **Riesgo P0:** `ExportSaveState` no guarda `requestedRows`; `TryUpgradeSmart` emite `MoneyChanged` por cada compra en bucle. |
| [`Assets/Scripts/Board/Pin.cs`](../../Assets/Scripts/Board/Pin.cs) | `MonoBehaviour` + `PinTuning` + `IPointer*` | 200 | Probabilidad/sesgo (`30%..70%`), nivel, 16 efectos de módulo, animaciones y atajos de ratón (`Ctrl`/`Shift`/doble clic). | Acoplado a `Physics2DRaycaster`; `PinTuning.Cost` con guarda logarítmica contra overflow. |
| [`Assets/Scripts/Board/PinModuleInventory.cs`](../../Assets/Scripts/Board/PinModuleInventory.cs) | `MonoBehaviour` + `BallPlans` | 86 | Propiedad 1-a-1 de módulos, equipamiento en pines, mejoras con `BallPlans` y contador global con reset en load. | `ImportSaveState` emite `Changed` dos veces (`ReleaseAll` + final). |
| [`Assets/Scripts/Board/SlotView.cs`](../../Assets/Scripts/Board/SlotView.cs) | `MonoBehaviour` | 41 | Render de multiplicador y animación elástica de caída en slots. | Requiere `SpriteRenderer.drawMode` `Sliced`/`Tiled` en escena; sin null-check en `multiplierText`. |

---

## 3. Balls (`Assets/Scripts/Balls/` — 5 scripts, 615 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Balls/BallBase.cs`](../../Assets/Scripts/Balls/BallBase.cs) | `MonoBehaviour` | 76 | Estado por bola, acumulación de bonos, duplicados, `ActiveBalls` y `VisualChanged`. | `ActiveBalls` sin `[RuntimeInitializeOnLoadMethod]` si se desactiva Domain Reload. |
| [`Assets/Scripts/Balls/BallBehaviour.cs`](../../Assets/Scripts/Balls/BallBehaviour.cs) | `ScriptableObject` + `BallSpecialKind` | 72 | Estrategia unificada para los 11 tipos especiales (`Basket`..`Constructor`), contactos múltiples, reacción química y aterrizaje. | Activos compartidos: sin estado mutable por instancia. |
| [`Assets/Scripts/Balls/BallController.cs`](../../Assets/Scripts/Balls/BallController.cs) | `MonoBehaviour` | 115 | Corrutinas `Traverse`/`MoveTo` (Bézier), modificadores, multi-contacto y pago. | Sin pooling de bolas; corrutina por salto; muta `bounceHeight` en instancia. |
| [`Assets/Scripts/Balls/BallDefinition.cs`](../../Assets/Scripts/Balls/BallDefinition.cs) | `ScriptableObject` | 37 | Configuración Flyweight de cada bola (`BallRule`, prefab, stats base, color). | Requiere `Prefab` no nulo. |
| [`Assets/Scripts/Balls/BallSpawner.cs`](../../Assets/Scripts/Balls/BallSpawner.cs) | `MonoBehaviour` + `BallBatchState` | 315 | FSM de tanda + orquestador de 4 tandas + Auto Batch, Split, `RandomOnly`, clonación (`MaxCloneDepth = 4`) y efectos. | Usa `CanMultiDuplicate` (`BallSpecialKind.Ghost`); `Overclock`/`Auto` verifican `CanLaunch` cada frame. |

---

## 4. Progression y Skills (`Assets/Scripts/Progression/` y `Assets/Scripts/Skills/` — 11 scripts, 593 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Progression/BatchEffectDefinition.cs`](../../Assets/Scripts/Progression/BatchEffectDefinition.cs) | `ScriptableObject` | 38 | Datos de efecto de tanda (`Dupliball`, `BouncyRage`, `Overclock`). | Campos públicos editables sin `OnValidate()`. |
| [`Assets/Scripts/Progression/BouncyBallySettings.cs`](../../Assets/Scripts/Progression/BouncyBallySettings.cs) | `ScriptableObject` | 57 | Catálogo maestro + balance global (`Resources.Load("BouncyBallySettings")`). | `Current` reintenta `Resources.Load` si falta el asset. |
| [`Assets/Scripts/Progression/ChallengeDefinition.cs`](../../Assets/Scripts/Progression/ChallengeDefinition.cs) | `ScriptableObject` | 22 | Definición de meta (`ChallengeMetric 0..14`) con recompensa en Cores. | Valores enteros fijos sincronizados con `excel_sync.py`. |
| [`Assets/Scripts/Progression/GachaDefinition.cs`](../../Assets/Scripts/Progression/GachaDefinition.cs) | `ScriptableObject` | 14 | Cápsula cerrada (`[MovedFrom("CapsuleDefinition")]`): coste, skill y pool. | IDs duplicados o vacíos invalidan la cápsula. |
| [`Assets/Scripts/Progression/PinModifierDefinition.cs`](../../Assets/Scripts/Progression/PinModifierDefinition.cs) | `ScriptableObject` | 23 | Definición de módulo de pin (`PinModifierEffect 0..15`). | Riesgo de colisión en enum entre implícitos `0..9` y explícitos `10..15`. |
| [`Assets/Scripts/Progression/ProgressionSystem.cs`](../../Assets/Scripts/Progression/ProgressionSystem.cs) | `MonoBehaviour` + `ProgressionCatalog` | 97 | Métricas de run, evaluación/reclamo de 37 metas, Cores y exportación. | `InvokeSafe` aísla excepciones en listeners; drop silencioso bajo lock `changing`. |
| [`Assets/Scripts/Progression/RewardCollection.cs`](../../Assets/Scripts/Progression/RewardCollection.cs) | `MonoBehaviour` | 83 | Sorteo Gacha sin reemplazo con Fisher-Yates y pesos `Luck`. | `Pool()` aloca listas en cada consulta de UI (`Remaining`, `CanOpen`, `Chance`). |
| [`Assets/Scripts/Progression/RewardDefinition.cs`](../../Assets/Scripts/Progression/RewardDefinition.cs) | `ScriptableObject` | 20 | Premio único Gacha (`CollectionRewardEffect 0..9`). | Exige `amount > 0` incluso para `Modifier`/`UnlockBall`. |
| [`Assets/Scripts/Skills/SkillAction.cs`](../../Assets/Scripts/Skills/SkillAction.cs) | `abstract ScriptableObject` | 8 | Estrategia abstracta para `SkillEffect.Custom`. | Sin subclases en el proyecto actual. |
| [`Assets/Scripts/Skills/SkillDefinition.cs`](../../Assets/Scripts/Skills/SkillDefinition.cs) | `ScriptableObject` | 102 | Datos de habilidad (`SkillEffect 0..15, 18..26`), curva de coste y `Details` (con descuento de Prestigio). | Mantener sin huecos los rangos `19..23` y `24..26`. |
| [`Assets/Scripts/Skills/SkillTreeController.cs`](../../Assets/Scripts/Skills/SkillTreeController.cs) | `MonoBehaviour` | 129 | Estado de 109 skills, compra, visibilidad y persistencia. | **Riesgo P0:** `Buy(s)` llama `Select(s)` + `BuySelected()`, pudiendo comprar el nodo previo si `Select` ignora `s`. |

---

## 5. UI, Audio y Visuals (`UI/`, `Audio/`, `Visuals/` — 21 scripts, 2.210 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/UI/BallBatchCard.cs`](../../Assets/Scripts/UI/BallBatchCard.cs) | `MonoBehaviour` | 84 | Tarjeta HUD de tanda (`0..3` manuales o `4` Auto) con pulso `Ready` y refresco temporizado. | Refresco acotado cada `0.25s` / `0.08s`. |
| [`Assets/Scripts/UI/BatchConfigurationUI.cs`](../../Assets/Scripts/UI/BatchConfigurationUI.cs) | `MonoBehaviour` | 197 | Modal de asignación de bolas (simple/split), efectos y toggle `Gambler Ball`. | No limpia `Button.onClick` en `OnDestroy`; refresca aunque esté cerrado. |
| [`Assets/Scripts/UI/DistributionChart.cs`](../../Assets/Scripts/UI/DistributionChart.cs) | `MaskableGraphic` | 47 | Histograma procedural de últimos 128 aterrizajes. | Redibuja TMP y malla aunque `Landings` esté oculto. |
| [`Assets/Scripts/UI/GaltonTheme.cs`](../../Assets/Scripts/UI/GaltonTheme.cs) | `static class` | 43 | Paleta, contraste por luminancia, colores de rama y acceso a sprites/fuente. | Carga `Roboto-Bold SDF` desde `Resources`. |
| [`Assets/Scripts/UI/GamblingPanel.cs`](../../Assets/Scripts/UI/GamblingPanel.cs) | `MonoBehaviour` | 64 | Controlador de ruleta `GamblerBall` con skip, Luck y watchdog en `Update`. | Solo cede z-order ante `SkillTree`. |
| [`Assets/Scripts/UI/GamePresentation.cs`](../../Assets/Scripts/UI/GamePresentation.cs) | `MonoBehaviour` (`+200`) | 350 | Mediador UI, `Time.timeScale`, Prestigio (4 reqs, mejoras, aviso HUD), atajos y Save/Reset. | **Riesgo P1:** `Escape` omite `PinWorkshopUI`; `1..4` activos con modales no pausantes; `GetComponentInParent` cada frame. |
| [`Assets/Scripts/UI/OptionsUI.cs`](../../Assets/Scripts/UI/OptionsUI.cs) | `MonoBehaviour` | 73 | Opciones de `ReducedMotion`, volumen SFX/Música y carpeta musical. | `BrowseFolder` solo abre diálogo nativo en Editor. |
| [`Assets/Scripts/UI/PinWorkshopUI.cs`](../../Assets/Scripts/UI/PinWorkshopUI.cs) | `MonoBehaviour` | 155 | Taller de pines: módulos (`UIListRow`), `UIHoldRepeater`, tuning, 4 modos y mejora por `BallPlans`. | **Riesgo P1:** `Refresh()` corre en cada `MoneyChanged` aunque esté cerrado. |
| [`Assets/Scripts/UI/ProgressionUI.cs`](../../Assets/Scripts/UI/ProgressionUI.cs) | `MonoBehaviour` | 187 | Paneles Goals, Landings y Gacha + animación de apertura de cápsula. | `CloseAll()` no detiene `AnimateCapsuleOpening`. |
| [`Assets/Scripts/UI/RouletteWheel.cs`](../../Assets/Scripts/UI/RouletteWheel.cs) | `MaskableGraphic` | 40 | Malla procedural de 10 sectores (`Multipliers`) y radios metálicos. | Borde exterior `1.05R` sobresale ligeramente del `RectTransform`. |
| [`Assets/Scripts/UI/SkillNodeUI.cs`](../../Assets/Scripts/UI/SkillNodeUI.cs) | `MonoBehaviour` + `IPointerClick` | 52 | Nodo de habilidad, doble clic de compra y celebración. | Coordina escala con `UIButtonMotion.SetRestingScale`. |
| [`Assets/Scripts/UI/SkillTreeLines.cs`](../../Assets/Scripts/UI/SkillTreeLines.cs) | `MaskableGraphic` | 76 | Enlaces Bézier cúbicos con glow, chevrón y pulsos animados. | `LateUpdate` llama `SetVerticesDirty()` cada frame si hay flujo activo. |
| [`Assets/Scripts/UI/UIButtonMotion.cs`](../../Assets/Scripts/UI/UIButtonMotion.cs) | `MonoBehaviour` + `IPointer*` | 52 | Resorte subamortiguado en 196 botones + sonido de clic + `HoverChanged`. | **Riesgo P0:** escala `0` permanente si `SetRestingScale` corre antes de `Awake` en `ReducedMotion`. |
| [`Assets/Scripts/UI/UIDragArea.cs`](../../Assets/Scripts/UI/UIDragArea.cs) | `MonoBehaviour` + `IDrag*`/`IScroll` | 91 | Paneo con inercia exponencial y zoom anclado al cursor. | `ResetView` al redimensionar ventana; `ClampPosition()` en `LateUpdate`. |
| [`Assets/Scripts/UI/UIHoldRepeater.cs`](../../Assets/Scripts/UI/UIHoldRepeater.cs) | `MonoBehaviour` + `IPointer*` | 35 | Repetición al mantener pulsado (`0.28s` inicial, `0.09s` intervalo) en Workshop. | Sin riesgos. |
| [`Assets/Scripts/UI/UIListRow.cs`](../../Assets/Scripts/UI/UIListRow.cs) | `MonoBehaviour` | 13 | Contenedor tipado de fila reutilizable (Goals, Gacha, Módulos). | Reemplaza búsquedas frágiles por `Transform.Find`. |
| [`Assets/Scripts/Audio/MusicFolderPlayer.cs`](../../Assets/Scripts/Audio/MusicFolderPlayer.cs) | `MonoBehaviour` | 124 | Reproductor de carpeta (`.mp3`/`.ogg`/`.wav`) con historial y shuffle. | **Riesgo P1:** se detiene si un clip descargado es `null`; `Uri` falla en rutas relativas. |
| [`Assets/Scripts/Audio/SoundManager.cs`](../../Assets/Scripts/Audio/SoundManager.cs) | `MonoBehaviour` | 84 | Síntesis PCM 44.1 kHz pentatónica con throttling y respaldo de clips. | Claves de caché diferenciadas (`Pin_`, `PinM_`, `PinH_`). |
| [`Assets/Scripts/Visuals/BallVisualEffects.cs`](../../Assets/Scripts/Visuals/BallVisualEffects.cs) | `MonoBehaviour` | 95 | Halo HDR, `TrailRenderer`, pulso de rebote y tope de `24` `Light2D`. | `valueProgress` satura a `$99` (divide `/ 2f` en vez de `/ 4f`). |
| [`Assets/Scripts/Visuals/GaltonColors.cs`](../../Assets/Scripts/Visuals/GaltonColors.cs) | `ScriptableObject` | 44 | Gradientes de pines, ciclos logarítmicos de bolas y tiers áureos de slots. | Salto al reiniciar ciclo en módulo `% ballCycleValue`. |
| [`Assets/Scripts/Visuals/GaltonEffects.cs`](../../Assets/Scripts/Visuals/GaltonEffects.cs) | `MonoBehaviour` | 304 | Pools (32 TMP, 10 `Light2D`, 12 rings), `ParticleSystem` (900), URP `Volume` y shake. | Inversión de prioridad en índice `0` de `PlayFlash`. |

---

## 6. Editor (`Assets/Editor/` — 2 scripts, 625 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Editor/GaltonEditorWindow.cs`](../../Assets/Editor/GaltonEditorWindow.cs) | `EditorWindow` + `BallDefinitionInspector` | 414 | Herramienta integral de autoría (`Tools/Bouncy Bally/Editor`) con grafo visual, creación/duplicado y editor inline de `BallBehaviour`. | `CreateBall` busca `"Assets/Prefab/Basic.prefab"` (cae al prefab de la 1.ª bola existente). |
| [`Assets/Editor/GaltonSceneBuilder.cs`](../../Assets/Editor/GaltonSceneBuilder.cs) | `static class` | 211 | `Tools/Bouncy Bally/Sync All`: repara IDs, sincroniza `BouncyBallySettings`, `109` `SkillNodeUI`, `BatchConfigurationUI` y borrado seguro `DeleteAsset`. | Sin riesgos críticos. |

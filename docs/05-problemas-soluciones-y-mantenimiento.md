# 05. Problemas, Soluciones y Mantenimiento

> **Versión:** Exhaustiva | [Ver síntesis Ejecutiva + Técnica](ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md) | [Volver al Índice](README.md)

---

## 1. Historial de Cambios, Refactorización y Patrones Defensivos

### 1.1 Hitos y refactorizaciones verificadas en Git y código actual

| Cambio / Hito | Problema previo / Síntoma | Solución aplicada en el código actual | Limitaciones o notas |
|---|---|---|---|
| **Refactorización de consolidación (`61` → `45` scripts, `13.951` → `5.088` LOC)** | Proliferación de micro-archivos y 11 subclases C# de `BallBehaviour`, cadenas `Transform.Find` frágiles en filas UI y generador de plantillas obsoleto (`GaltonScriptTemplates`). | Unificación de los 11 comportamientos en [`BallBehaviour.cs`](../Assets/Scripts/Balls/BallBehaviour.cs) (`BallSpecialKind`), reemplazo de `Transform.Find` por [`UIListRow.cs`](../Assets/Scripts/UI/UIListRow.cs), unificación de utilidades en sus dominios (`GaltonNumbers`, `PinTuning`, `BallPlans`, `BallBatchState`, `BallDefinitionInspector`) y eliminación de `GaltonScriptTemplates` / `GaltonAssetDeletion` (movido a `GaltonSceneBuilder.DeleteAsset`). | Menor granularidad de archivos individuales; mantener estables los valores numéricos de `BallSpecialKind`, `PinModifierEffect`, `SkillEffect` y `ChallengeMetric`. |
| **Rediseño de Prestigio y Gacha (`GameManager.TryPrestige`)** | Umbral fijo de `$2,500`, ausencia de escalado de costes y pérdida permanente de recompensas Gacha no-módulo tras ascender. | Exige 4 requisitos simultáneos (`PrestigeRunThreshold`, `PrestigeMinSkillLevels`, `PrestigeMinUnlockedBalls`, `PrestigeMinBoardRows`), escala costes con `PrestigeCostMultiplier` (`PrestigeMultiplier^0.90`) y resetea intencionadamente `Inventory`, `Progression` y `Collection` en `ResetRunState(true)` para re-jugar metas y gachas cada ascensión. | El jugador debe volver a desbloquear módulos/recompensas de run en cada ascensión, compensado por *Bonus Cores* y multiplicadores permanentes. |
| **Detección de Ghost sin nombre mágico (`BallBehaviour.CanMultiDuplicate`)** | `BallSpawner` detectaba la capacidad de re-duplicarse buscando `"Ghost"` en `Title`. | Ahora consulta `specialKind == BallSpecialKind.Ghost` en `BallBehaviour.CanMultiDuplicate`. | `GaltonEffects.PlaySlot` aún comprueba `ball.Title.Contains("Golden")` además de `custom.rewardFactor >= 5d`. |
| **Refresco temporizado en `BallBatchCard` y coste real en `SkillDefinition`** | `BallBatchCard` reconstruía strings cada frame por el *pity timer*; `SkillDefinition.Details` mostraba el coste sin descuento de Prestigio. | `BallBatchCard` refresca cada `0.25s` (reposo) o `0.08s` (activo/recarga); `SkillDefinition.Details` consulta `GameManager.Instance.GetSkillCost(this, level)`. | — |
| **Correcciones históricas (`20442e4`, `0b42bb0`, `bca76df`)** | `Sticky` con rebotes excesivos, slots estrechos, spawn dentro de cámara, ruleta automática sin clic e IDs de escena repetidos. | `Sticky` probabilístico (`RollContacts`), `slotWidthRatio = 0.96`, `GetSpawnPosition` sobre el borde superior de cámara, `GamblingPanel.Spin` esperando clic y `GaltonSceneBuilder.Sync` con `109` `SkillNodeUI` válidos. | — |

### 1.2 Soluciones defensivas activas en el código actual

| Mecanismo defensivo | Archivo y método exacto | Problema que previene |
|---|---|---|
| **Watchdog de ruleta huérfana** | [`GamblingPanel.Update()`](../Assets/Scripts/UI/GamblingPanel.cs#L21) | Si la `Gambler Ball` dueña (`owner`) se destruye al hacer Prestigio/Reset en mitad de una tirada, oculta `root` y desbloquea futuros giros. |
| **Guardas de re-entrada** | [`ProgressionSystem.cs`](../Assets/Scripts/Progression/ProgressionSystem.cs) (`changing`) y [`RewardCollection.cs`](../Assets/Scripts/Progression/RewardCollection.cs) (`opening`) | Evitan recursión infinita si un listener de `Changed` intenta mutar estado, aislando excepciones mediante `ProgressionCatalog.InvokeSafe`. |
| **Captura diferida de escala en slots y bolas** | [`BallBase.CaptureRestingScale()`](../Assets/Scripts/Balls/BallBase.cs#L32) y [`SlotView.Setup()`](../Assets/Scripts/Board/SlotView.cs#L15) (`scaleCaptured`) | Resuelve el orden de inicialización cuando `BallController.Setup` escala por `sizeFactor` o cuando `SlotView` inactivos en escena arrancan por primera vez. |
| **Reconstrucción forzada de `ScrollRect` y máscara** | [`ProgressionUI.OpenGacha()`](../Assets/Scripts/UI/ProgressionUI.cs#L72-L73) | `ForceUpdateCanvases()`, `ForceRebuildLayoutImmediate()` y `RectMask2D.PerformClipping()` evitan elementos recortados al abrir Gacha. |
| **Guarda logarítmica contra overflow** | [`PinTuning.Cost()`](../Assets/Scripts/Board/Pin.cs#L16-L22) | Evalúa el logaritmo antes de `Math.Pow`, devolviendo `+Infinity` (`"MAX"`) en lugar de `NaN` o cobros corruptos. |
| **Redondeo previo al techo de costes** | [`SkillDefinition.CostAt()`](../Assets/Scripts/Skills/SkillDefinition.cs#L54), [`Pin.UpgradeCost`](../Assets/Scripts/Board/Pin.cs#L55) | `Math.Round(..., 6)` evita que imprecisiones IEEE-754 de `float→double` disparen `Math.Ceiling` en +1 unidad. |
| **Bloqueo de multi-clic al equipar módulos** | [`Pin.OnPointerClick()`](../Assets/Scripts/Board/Pin.cs#L179-L180) (`placementClickSequence`) | Impide que un doble clic rápido al colocar un módulo en un pin dispare también la compra de nivel del pin. |
| **Instanciación dinámica vía `UIListRow`** | [`PinWorkshopUI.Initialize()`](../Assets/Scripts/UI/PinWorkshopUI.cs#L33-L39), [`ProgressionUI.Initialize()`](../Assets/Scripts/UI/ProgressionUI.cs#L43-L56) | Genera todas las filas de módulos (`16`), metas (`37`) y cápsulas (`6`) desde prefabs `UIListRow` al iniciar sin requerir edición manual de la escena. |

---

## 2. Bugs Verificados, Riesgos Técnicos y Cuellos de Botella en el Código Actual

### 2.1 Severidad Alta (Afectación funcional directa al jugador o datos)

1. **Pérdida de expansión de tablero pendiente al guardar partida**
   - **Ubicación:** [`GaltonBoard.ExportSaveState()`](../Assets/Scripts/Board/GaltonBoard.cs#L80).
   - **Problema:** Exporta `d.boardRows = rows`, ignorando `requestedRows`. Si el jugador compra `BoardRows` mientras hay bolas en vuelo (`pendingBalls > 0`) y guarda/cierra antes de que aterrice la última bola, la fila pagada se pierde al recargar la partida.
   - **Solución:** Exportar `Math.Max(rows, requestedRows)`.

2. **Corrupción potencial a escala `0` en `UIButtonMotion.SetRestingScale()` con `ReducedMotion` activo**
   - **Ubicación:** [`UIButtonMotion.SetRestingScale()`](../Assets/Scripts/UI/UIButtonMotion.cs#L20-L25) y [`Awake()`](../Assets/Scripts/UI/UIButtonMotion.cs#L17).
   - **Problema:** Antes de que un `GameObject` inicialmente inactivo ejecute `Awake()`, `initial` vale `Vector3.zero`. Si se invoca `SetRestingScale()` mientras `GaltonEffects.ReducedMotion == true`, asigna `transform.localScale = Vector3.zero`; al activarse después, `Awake()` captura `initial = Vector3.zero`.
   - **Solución:** Inicializar `if (initial == Vector3.zero) initial = transform.localScale;` dentro de `SetRestingScale()`.

3. **Posible compra de habilidad previa en `SkillTreeController.Buy(SkillDefinition)`**
   - **Ubicación:** [`SkillTreeController.Buy()`](../Assets/Scripts/Skills/SkillTreeController.cs#L92-L93).
   - **Problema:** Ejecuta `Select(s); BuySelected();`. Si `Select(s)` ignora `s` (por estar oculto o no estar en `skills`), `selected` conserva la habilidad anterior y `BuySelected()` compra esa otra habilidad.
   - **Solución:** Comprobar `if (selected == s) BuySelected();` o hacer que `Select` devuelva `bool`.

4. **Escape no cierra `PinWorkshopUI` y atajos `1..4` activos tras ventanas no pausantes**
   - **Ubicación:** [`GamePresentation.Update()`](../Assets/Scripts/UI/GamePresentation.cs#L276-L288).
   - **Problema:** La cascada de `Escape` comprueba `optionsUI`, `prestigeWindow`, `tree`, `batchConfiguration`, `progression` y `settings`, pero **omite `workshop.IsOpen`**, abriendo Settings por encima en lugar de cerrar el taller. Además, las teclas `1..4` siguen lanzando tandas cuando están abiertos `SkillTree`, `Workshop` o `BatchConfiguration`.

5. **Estancamiento de música en archivos inválidos y ruta relativa en `MusicFolderPlayer`**
   - **Ubicación:** [`MusicFolderPlayer.LoadRoutine()`](../Assets/Scripts/Audio/MusicFolderPlayer.cs#L108-L109) y [`OpenFolderInExplorer()`](../Assets/Scripts/Audio/MusicFolderPlayer.cs#L51).
   - **Problema:** Si `req.result == Success` pero `DownloadHandlerAudioClip.GetContent(req)` devuelve `null` (archivo corrupto/vacío), hace `yield break` sin intentar cargar la pista siguiente (`req.result != Success` sí avanza). Además, `new Uri(musicFolder)` falla si el usuario introduce una ruta relativa manualmente en `folderInput`.

### 2.2 Severidad Media (Rendimiento, GC, higiene de eventos y detalles visuales)

6. **Refrescos de UI cuando las ventanas están cerradas o en otra pestaña:**
   - [`PinWorkshopUI.Refresh()`](../Assets/Scripts/UI/PinWorkshopUI.cs#L90) y [`BatchConfigurationUI.Refresh()`](../Assets/Scripts/UI/BatchConfigurationUI.cs#L70) reconstruyen textos y botones en cada `MoneyChanged` / `ProgressChanged` aunque sus paneles estén cerrados (`!IsOpen`). *(Nota: `BatchConfigurationUI` sí necesita mantener actualizado el `openButton` ante desbloqueos, pero puede omitir el resto cuando `!IsOpen`).*
   - [`DistributionChart.AddResult()`](../Assets/Scripts/UI/DistributionChart.cs#L18) recalcula las `9` etiquetas TMP y llama `SetVerticesDirty()` por cada bola caída aunque `Landings` esté cerrado.
   - [`ProgressionUI.Refresh()`](../Assets/Scripts/UI/ProgressionUI.cs#L78) evalúa las `37` metas y las `6` cápsulas aunque solo esté abierta la pestaña `Stats` (`Landings`).
   - [`RewardCollection.Pool()`](../Assets/Scripts/Progression/RewardCollection.cs#L60) aloca `List`/`HashSet` y valida todo el catálogo en cada llamada a `Remaining`/`CanOpen`/`Chance`.
   - [`SkillTreeLines.LateUpdate()`](../Assets/Scripts/UI/SkillTreeLines.cs#L17) llama `SetVerticesDirty()` cada frame mientras el árbol está abierto con flujo activo.

7. **Trabajo en rutas calientes y ausencia de Object Pooling para bolas:**
   - `BallSpawner` usa `Instantiate`/`Destroy` por cada bola y `BallController.MoveTo` crea una corrutina por cada salto.
   - [`GaltonBoard.TryUpgradeSmart()`](../Assets/Scripts/Board/GaltonBoard.cs#L119-L125) llama `GameManager.TrySpendMoney` dentro del bucle (disparando `MoneyChanged` por cada pin en `MAX ALL`, hasta `200` veces en un clic).
   - [`GamePresentation.Update()`](../Assets/Scripts/UI/GamePresentation.cs#L273) ejecuta `GetComponentInParent<TMP_InputField>()` / `<InputField>()` cada frame mientras haya un objeto seleccionado en `EventSystem`.

8. **Detalles menores de estado, VFX, guardado y editor:**
   - [`GaltonEffects.PlayFlash()`](../Assets/Scripts/Visuals/GaltonEffects.cs#L229-L237): si los 10 slots están ocupados, `sel` empieza en `0` y un flash normal puede desalojar un flash prioritario en el índice `0`.
   - [`BallVisualEffects.UpdateVisuals()`](../Assets/Scripts/Visuals/BallVisualEffects.cs#L62): divide `Log10(..., 10000)` entre `2f` en lugar de `4f`, saturando `valueProgress = 1` ya en `$99`.
   - [`ProgressionUI.CloseAll()`](../Assets/Scripts/UI/ProgressionUI.cs#L76): no detiene `AnimateCapsuleOpening` (`StopAllCoroutines()`).
   - [`BatchConfigurationUI.OnDestroy()`](../Assets/Scripts/UI/BatchConfigurationUI.cs#L196): no limpia los listeners `onClick` registrados en `Initialize()`.
   - [`SaveSystem.SaveNow()`](../Assets/Scripts/Economy/SaveSystem.cs#L75): `File.Delete` + `File.Move` en lugar de `File.Replace`, y `autosaveTimer` escribe cada `30s` aunque `dirty == false`; `version = 1` no se valida al cargar.
   - Registros estáticos sin `[RuntimeInitializeOnLoadMethod]` (`BallBase.ActiveBalls`, `BallController.ActiveControllers`, `BallVisualEffects.activeLights`, `BouncyBallySettings.current`) retendrían estado si se desactiva Domain Reload en Editor.
   - [`ProjectSettings/EditorBuildSettings.asset`](../ProjectSettings/EditorBuildSettings.asset): `Assets/Scenes/Mayne.unity` aparece actualmente con `enabled: 0` (verificar antes de generar builds).

---

## 3. Guía de Mantenimiento y Extensión

### 3.1 Cómo añadir contenido nuevo sin romper dependencias

| Qué añadir | Procedimiento seguro paso a paso | Precauciones críticas |
|---|---|---|
| **Nueva Bola (`BallDefinition` + `BallBehaviour`)** | 1. Si necesita un comportamiento mecánico nuevo, añadir un valor al enum `BallSpecialKind` e implementarlo en [`BallBehaviour.cs`](../Assets/Scripts/Balls/BallBehaviour.cs) (o reutilizar los parámetros numéricos existentes en un nuevo `.asset` de `BallBehaviour`).<br>2. En `Tools/Bouncy Bally/Editor` (pestaña `Balls`) crear/duplicar la `BallDefinition` dentro de `Assets/Resources/ExtraBalls/`. *(Nota: `GaltonEditorWindow.CreateBall()` busca `"Assets/Prefab/Basic.prefab"` y, si no existe, clona el prefab de la primera bola existente).*<br>3. Asignar `customBehavior` y crear su habilidad `UnlockBall` si no es `RandomOnly`.<br>4. Ejecutar **`Tools/Bouncy Bally/Sync All`**. | En [`GaltonEffects.PlaySlot`](../Assets/Scripts/Visuals/GaltonEffects.cs#L149) evitar usar `"Golden"` en `Title` si no se quiere efecto Jackpot automático; en bolas `RandomOnly`, verificar `prefab != null` y `appearanceChance`. |
| **Nueva Habilidad (`SkillDefinition`)** | 1. Usar pestaña `Tree` (`+ Root` / `+ Child`) o `Skills` en `GaltonEditorWindow` (o importar vía `python3 Tools/excel_sync.py import`).<br>2. Configurar `effect`, `targetBalls`/`unlockEffect`, `costGrowth`, `position` y `prerequisite` sin ciclos.<br>3. Si se añade un nuevo valor a `SkillEffect`, colocarlo `>= 27` (sin tocar `0..15` ni `18..26`) y actualizar `GameManager`, `SkillDefinition` y `Tools/excel_sync.py`.<br>4. Ejecutar **`Sync All`** para regenerar y cablear los `SkillNodeUI` en `Mayne.unity`. | No insertar nuevos `SkillEffect` dentro de `19..23` (`IsAutoBatchSkill`) ni `24..26` (`IsBatchEffectSkill`). |
| **Nuevo Modificador de Pin (`PinModifierDefinition`)** | 1. Crear asset en `Assets/Modifiers/` desde `GaltonEditorWindow` (pestaña `Pins`), verificando `id` único (`Fix IDs`).<br>2. Si añade efecto nuevo en `PinModifierEffect`, asignar valor explícito `>= 16` e implementarlo en [`Pin.ResolveContactBonus`](../Assets/Scripts/Board/Pin.cs#L118) (y en `BallController.Traverse` si altera velocidad o clonación).<br>3. Vincular un `RewardDefinition` que lo otorgue dentro de una `GachaDefinition`.<br>4. Ejecutar **`Sync All`**. *(`PinWorkshopUI` clona las filas automáticamente en runtime).* | **Peligro de colisión en enum:** `PinModifierEffect` mezcla implícitos (`0..9`) con explícitos (`Magnet = 10..15`). Nunca insertar antes de `Magnet` sin explicitar número. |
| **Nueva Meta (`ChallengeDefinition`) o Gacha (`GachaDefinition`)** | 1. Crear en `Assets/Goals/` o `Assets/Gacha/` con `id` único no vacío (para metas puede usarse `Tools/excel_sync.py`).<br>2. Enlazar `RewardDefinition`s únicas en `gacha.rewards` con `amount > 0` y `weight > 0`.<br>3. Ejecutar **`Sync All`**. *(`ProgressionUI` instancia las filas al arrancar).* | En `ChallengeMetric`, **preservar los valores enteros `0..14`** usados por los assets existentes y mantener sincronizado `Tools/excel_sync.py`. |
| **Nuevo Efecto de Tanda (`BatchEffectDefinition`)** | 1. Crear `.asset` en `Assets/Effects/` desde la pestaña `Effects`.<br>2. Si añade nuevo `BatchEffectType`, actualizar `BatchEffectDefinition.IsTimed`, `BallSpawner`, `BatchConfigurationUI.BuildEffectExplanation` y `SoundManager`.<br>3. Ejecutar **`Sync All`** para que `GaltonSceneBuilder.SyncBatchChoices` sincronice `effectChoices` en `BatchConfigurationUI`. | Verificar que la plantilla de botón de `effectChoices` en `Mayne.unity` exista para clonar si aumenta el número de efectos. |

### 3.2 Configuraciones Críticas que Deben Mantenerse Intactas

| Configuración / Contrato | Valor o Ubicación Exacta | Consecuencia si se altera |
|---|---|---|
| **Escena única** | `Assets/Scenes/Mayne.unity` (activar `enabled: 1` en `ProjectSettings/EditorBuildSettings.asset` al compilar) | `GaltonSceneBuilder` opera sobre la escena activa; si está `enabled: 0` el build no incluirá la escena. |
| **Rutas `Resources` fijas** | `Assets/Resources/BouncyBallySettings.asset` (`"BouncyBallySettings"`), `Assets/Resources/ExtraBalls/` (`"ExtraBalls"`), `Roboto-Bold SDF` | Falla el arranque de `GameManager` y desaparecen las 11 bolas extra. |
| **Orden de ejecución (`[DefaultExecutionOrder]`)** | `GameManager` (`-200`), `GaltonBoard` (`-100`), resto (`0`), `GamePresentation` (`+200`) | `NullReferenceException` en `Awake`/`Start` o carga de partida antes de inicializar UI/tablero. |
| **Interacción de Pines** | `CircleCollider2D` (`m_IsTrigger = 1`, `radius = 1.2`) en `Assets/Prefab/Pin.prefab` + `Physics2DRaycaster` en `Main Camera` | Los pines dejan de responder a hover/clic en el tablero y en Pin Workshop. |
| **Prefabs `UIListRow` y jerarquía en escena** | `Assets/Prefab/UI/{ModuleRow,GoalRow,GachaBoxRow}.prefab` y `Mayne.unity` (`109` `SkillNodeUI`, `9` `SlotView`, `5` `BallBatchCard`) | Las listas dinámicas de Workshop, Goals y Gacha o el árbol de habilidades quedan vacíos. |
| **Input System** | `activeInputHandler: 1` (`ProjectSettings/ProjectSettings.asset`) | Si se pasa a `0` (Legacy only), el `InputSystemUIInputModule` de `EventSystem` deja de funcionar. |

### 3.3 Lista Consolidada `[Configurado en Inspector / Pendiente de verificar]`

1. **`ProjectSettings/EditorBuildSettings.asset`:** `Assets/Scenes/Mayne.unity` figura con `enabled: 0`; activar `enabled: 1` antes de generar un Build ejecutable.
2. **`Mayne.unity` — 16 slots `AudioClip` en `SoundManager`:** Si no tienen clips asignados, el audio funciona vía síntesis procedural; si se asignan clips externos en Inspector, verificar niveles de ganancia en `PlayClip`.
3. **`Mayne.unity` — `SpriteRenderer.drawMode` en `Slot 1..9` y `sparksSystem` en `GaltonEffects`:** Confirmar que `SlotView` use `Sliced`/`Tiled` para escalar `plate.size` y que `sparksSystem` tenga asignado el material aditivo de partículas URP deseado.
4. **`Mayne.unity` — `Canvas` de `SkillTreeLines`:** Verificar en el Inspector si `Connections` reside en un sub-`Canvas` propio aislado de los `109` `SkillNodeUI` para minimizar rebuilds de malla durante animaciones.
5. **`Assets/Settings/InputSystem_Actions.inputactions`:** Referenciado en `EditorBuildSettings.asset`, no utilizado en `Mayne.unity` (que usa `DefaultInputActions` en `EventSystem`).

# 05. Problemas, Soluciones y Mantenimiento

> **Versión:** Exhaustiva | [Ver síntesis Ejecutiva + Técnica](ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md) | [Volver al Índice](README.md)

---

## 1. Historial Real de Problemas y Soluciones en Git + Patrones Defensivos

### 1.1 Incidencias documentadas en el historial de Git

| Commit(s) | Problema / Síntoma | Causa raíz técnica | Solución aplicada (archivo / método) | Limitaciones o trade-offs |
|---|---|---|---|---|
| `543a49b` | El grafo del editor mostraba niveles erróneos en habilidades de nivel único. | `GaltonEditorWindow.RebuildNodeCache()` usaba un cálculo heredado `EffectiveMaxLevel(skill)` distinto de la propiedad real de runtime. | Se sustituyó por `skill.MaxLevel` en [`GaltonEditorWindow.cs`](../Assets/Editor/GaltonEditorWindow.cs) (actualmente L573). | Si se añaden nuevos valores a `SkillDefinition.IsSingleLevel`, debe mantenerse coherencia con los assets ya guardados. |
| `b8e316f`, `7bf06a5`, `bca76df` | Nodos restaurados en el árbol de habilidades desaparecían o colisionaban en escena. | Los nodos YAML restaurados en la escena tenían IDs de escena repetidos o `fileID` inválidos respecto al estándar de Unity. | Reasignación de `fileID` únicos válidos y preservación de layout en escena (`SampleScene.unity`, luego reemplazada por `Mayne.unity`). | Edición directa de escena propensa a errores si no se ejecuta `GaltonSceneBuilder.Sync()`. |
| `20442e4` | Sticky Ball garantizaba rebotes infinitos/excesivos y los slots eran visualmente estrechos al ampliar filas. | No existía probabilidad por pin (`repeatContactChance`) y `GaltonBoard.RefreshSlots()` usaba un ancho fijo `spacingX * 0.88f` sin altura parametrizable. | Se añadió `repeatContactChance` (`0.3`) y `ContactCount()` / `RollContacts()` (hoy en [`StickyBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/StickyBallBehaviour.cs)), más `slotWidthRatio = 0.96f` y `slotHeight = 0.48f` en [`BouncyBallySettings.cs`](../Assets/Scripts/Progression/BouncyBallySettings.cs) y [`SlotView.Setup`](../Assets/Scripts/Board/SlotView.cs). | `SlotView.Setup` asume `SpriteRenderer.drawMode` compatible (`Sliced`/`Tiled`) para respetar `plate.size`. |
| `0b42bb0` | Las bolas aparecían dentro del tablero visible y la ruleta de Gambler giraba sola al instante sin interacción. | `GetSpawnPosition` sumaba un offset fijo `+0.9f` al primer pin y `GamblingPanel.Spin` arrancaba el giro de inmediato. | [`GaltonBoard.GetSpawnPosition`](../Assets/Scripts/Board/GaltonBoard.cs#L393-L401) proyecta al borde superior de cámara (`viewport.y = 1f`) + margen; [`GamblingPanel.Spin`](../Assets/Scripts/UI/GamblingPanel.cs#L43-L137) espera clic en `spinButton`. | Mientras espera clic del usuario, la tanda queda en fase `Dropping` y `result.landed` sigue en `0`. |
| `bf2d2e8` → `65da5e1` → `715ebc2` → `f2a7fa4` | Dificultad para mantener múltiples subclases/prefabs (`BallSpecial.cs`, `BallLucky.cs`, `BallTypeSelector.cs`) sincronizados con desbloqueos y UI. | Herencia rígida de `MonoBehaviour` por cada tipo de bola. | Refactorización hacia composición basada en estrategia [`BallBehaviour`](../Assets/Scripts/Balls/BallBehaviour.cs) (`ScriptableObject`) con 11 subclases bajo `Assets/Scripts/Balls/Behaviors/` y prefabs uniformes. | El generador de editor [`GaltonScriptTemplates.cs`](../Assets/Editor/GaltonScriptTemplates.cs) quedó apuntando al antiguo patrón `BallBase`. |

### 1.2 Soluciones defensivas ya implementadas en el código

| Mecanismo defensivo | Archivo y método exacto | Problema que previene y trade-off |
|---|---|---|
| **Watchdog de ruleta huérfana** | [`GamblingPanel.Update()`](../Assets/Scripts/UI/GamblingPanel.cs#L30-L41) | Si la bola dueña (`owner`) se destruye al hacer Prestigio/Reset en mitad de una tirada, oculta `root` y desbloquea futuros giros. |
| **Guardas de re-entrada** | [`ProgressionSystem.cs`](../Assets/Scripts/Progression/ProgressionSystem.cs) (`changing`) y [`RewardCollection.cs`](../Assets/Scripts/Progression/RewardCollection.cs) (`opening`) | Evitan recursión infinita si un listener de `Changed` intenta mutar estado, aunque **descartan silenciosamente** las mutaciones síncronas anidadas. |
| **Captura diferida de escala en bolas y slots** | [`BallBase.Update()`](../Assets/Scripts/Balls/BallBase.cs#L120-L127) (`pendingScaleCapture`) y [`SlotView.Setup()`](../Assets/Scripts/Board/SlotView.cs#L26-L31) (`scaleCaptured`) | Resuelve el orden de inicialización cuando `BallController.Setup` escala después de `BallBase.Setup` o cuando los `SlotView 8..9` arrancan inactivos sin haber ejecutado `Awake`. |
| **Reconstrucción forzada de `ScrollRect` y máscara** | [`ProgressionUI.OpenGacha()`](../Assets/Scripts/UI/ProgressionUI.cs#L488-L500) | `ForceUpdateCanvases()`, `ForceRebuildLayoutImmediate()` y `RectMask2D.PerformClipping()` evitan elementos recortados o desplazados al abrir la pestaña Gacha. |
| **Guarda logarítmica contra overflow** | [`PinTuning.Cost()`](../Assets/Scripts/Board/PinTuning.cs#L11-L20) | Evalúa `Log(first) + purchases^2 * Log(exponent) > Log(double.MaxValue) - 1` antes de llamar a `Math.Pow`, devolviendo `+Infinity` (`"MAX"`) en vez de `NaN` o cobros corruptos. |
| **Redondeo previo al techo de costes** | [`SkillDefinition.CostAt()`](../Assets/Scripts/Skills/SkillDefinition.cs#L58), [`Pin.UpgradeCost`](../Assets/Scripts/Board/Pin.cs#L214) | `Math.Round(..., 6)` evita que imprecisiones IEEE-754 de `float→double` (ej. `1.15f`) disparen `Math.Ceiling` en +1 unidad. |
| **Bloqueo de multi-clic al equipar módulos** | [`Pin.OnPointerClick()`](../Assets/Scripts/Board/Pin.cs#L350-L372) (`placementClickSequence`) | Impide que un doble clic rápido al colocar un módulo en un pin dispare también la compra de nivel del pin. |
| **Clonación dinámica de filas faltantes** | [`PinWorkshopUI.PopulateMissingModuleRows()`](../Assets/Scripts/UI/PinWorkshopUI.cs#L147-L188), [`ProgressionUI.EnsureGoalRows()` / `EnsureBoxRows()`](../Assets/Scripts/UI/ProgressionUI.cs#L355-L466) | Absorbe nuevos assets de `BouncyBallySettings` (modificadores 11–16, metas 22–37, cápsulas 4–6) sin exigir edición manual de la escena `Mayne.unity`. |

---

## 2. Bugs Activos, Riesgos Técnicos y Cuellos de Botella

### 2.1 Severidad Crítica (Afectación funcional directa al jugador o datos)

1. **Pérdida permanente de recompensas de Gacha al hacer Prestigio**
   - **Ubicación:** [`GameManager.TryPrestige()`](../Assets/Scripts/Economy/GameManager.cs#L594-L645).
   - **Problema:** `TryPrestige()` resetea `globalUpgrades` y `unlockedBalls`, pero **no** reinicia `RewardCollection` ni re-aplica las recompensas permanentes ya reclamadas (`BallValue`, `RewardFactor`, `PinBonus`, `SlotBonus`, `UnlockBall`, `LuckBonus`, `CooldownBoost`, `BallSpeed`). Solo sobreviven los `PinModifierDefinition` guardados en `PinModuleInventory`. Como `RewardCollection` impide reclamar de nuevo el mismo `id`, esas recompensas de cápsula se pierden para el resto de la partida guardada.
   - **Solución:** Re-aplicar las recompensas no-modificador de `collection.ClaimedIds` tras resetear la run (o separar los bonos permanentes de colección en un bloque propio independiente de `globalUpgrades`).

2. **Posible compra de una habilidad distinta a la pulsada en `SkillTreeController.Buy`**
   - **Ubicación:** [`SkillTreeController.Buy(SkillDefinition skill)`](../Assets/Scripts/Skills/SkillTreeController.cs#L231-L235).
   - **Problema:** Ejecuta `Select(skill); BuySelected();`. Si `Select(skill)` rechaza el parámetro (p. ej. nodo invisible o fuera de `skills`), `selected` conserva el nodo anterior y `BuySelected()` procede a comprar esa otra habilidad.
   - **Solución:** Hacer que `Select` devuelva `bool` o comprobar `if (selected == skill) BuySelected();`.

3. **Corrupción permanente a escala `0` en botones con `ReducedMotion` activo**
   - **Ubicación:** [`UIButtonMotion.SetRestingScale()`](../Assets/Scripts/UI/UIButtonMotion.cs#L26-L37) y [`Awake()`](../Assets/Scripts/UI/UIButtonMotion.cs#L18-L23).
   - **Problema:** Antes de que un GameObject inactivo ejecute su primer `Awake()` (como nodos del árbol inicialmente ocultos), `initial` vale `Vector3.zero`. Si `SkillNodeUI.Refresh()` llama a `SetRestingScale()` con `GaltonEffects.ReducedMotion == true`, la línea 34 asigna `transform.localScale = Vector3.zero`. Al activarse el nodo más tarde, `Awake()` captura `initial = Vector3.zero`, dejando el nodo invisible de forma permanente.
   - **Solución:** Garantizar inicialización perezosa de `initial` dentro de `SetRestingScale()` antes de multiplicar.

4. **Pérdida de expansión de tablero pendiente al guardar partida**
   - **Ubicación:** [`GaltonBoard.ExportSaveState()`](../Assets/Scripts/Board/GaltonBoard.cs#L151-L176).
   - **Problema:** Exporta `boardRows = rows`, ignorando `requestedRows`. Si el jugador compra `BoardRows` mientras hay bolas en vuelo y cierra/guarda antes de que aterrice la última, la nueva fila pagada desaparece al recargar.
   - **Solución:** Guardar `Math.Max(rows, requestedRows)` (o un campo dedicado `requestedRows`) ya que las bolas no se persisten entre sesiones.

### 2.2 Severidad Alta (Bugs visuales/UX, inconsistencias o bloqueos parciales)

5. **Escape no cierra Pin Workshop y teclas `1..4` operan tras ventanas no pausantes**
   - **Ubicación:** [`GamePresentation.Update()`](../Assets/Scripts/UI/GamePresentation.cs#L468-L516).
   - **Problema:** La cascada de `Escape` comprueba `optionsUI`, `prestigeWindow`, `tree`, `batchConfiguration`, `progression` y `settings`, pero **omite `workshop.IsOpen`**, abriendo Settings por encima en lugar de cerrar el taller. Además, las teclas `1..4` siguen lanzando bolas detrás de `SkillTree`, `Workshop` y `BatchConfiguration` porque esas ventanas no pausan `Time.timeScale`, y `Escape` cierra `OptionsUI` incluso mientras el usuario escribe en `folderInput`.

6. **Estancamiento de música en archivos corruptos y excepción en rutas relativas**
   - **Ubicación:** [`MusicFolderPlayer.LoadAndPlayRoutine()`](../Assets/Scripts/Audio/MusicFolderPlayer.cs#L325-L385) y [`OpenFolderInExplorer()`](../Assets/Scripts/Audio/MusicFolderPlayer.cs#L275-L283).
   - **Problema:** Cuando `DownloadHandlerAudioClip.GetContent(request)` devuelve `null`, la corrutina hace `yield break` sin avanzar a la siguiente pista (al contrario que el error de `request.result`). Además, `new Uri(...)` lanza `UriFormatException` si el jugador introduce una ruta relativa en `OptionsUI.folderInput`.

7. **Estado transaccional inconsistente durante `RewardCollection.TryOpen`**
   - **Ubicación:** [`RewardCollection.TryOpen()`](../Assets/Scripts/Progression/RewardCollection.cs#L109-L126).
   - **Problema:** Añade la recompensa a `claimed` y cobra tickets (`progress.TrySpendTickets`, que dispara `ProgressionSystem.Changed` síncronamente hacia `SaveSystem`/`UI`) **antes** de llamar a `game.ApplyCollectionReward(selected)`. Si ocurre una excepción en `ApplyCollectionReward`, el ticket queda cobrado y la recompensa marcada como reclamada sin haber sido otorgada.

8. **Coste sin descuento de Prestigio en descripción de habilidades y panel obsoleto**
   - **Ubicación:** [`SkillDefinition.Details()`](../Assets/Scripts/Skills/SkillDefinition.cs#L158) y [`SkillTreeController.Refresh()`](../Assets/Scripts/Skills/SkillTreeController.cs#L276).
   - **Problema:** `Details()` muestra el coste base `CostAt(level)` mientras el botón de compra muestra el coste real con descuento de Prestigio (`GetSkillCost`). Además, si `selected == null` en `Refresh()`, el retorno temprano deja los textos previos del panel lateral en pantalla.

9. **Inversión de prioridad en pool de luces y pérdida de shader en builds**
   - **Ubicación:** [`GaltonEffects.PlayFlash()`](../Assets/Scripts/Visuals/GaltonEffects.cs#L601-L622) y [`Awake()`](../Assets/Scripts/Visuals/GaltonEffects.cs#L161).
   - **Problema:** `selected` arranca en `0` cuando las 10 `Light2D` están ocupadas; un flash de pin normal (`priority = false`) puede terminar desalojando una `Light2D` prioritaria de slot (`priority = true`) si está en el índice `0`. Por otro lado, `Shader.Find("Universal Render Pipeline/Particles/Unlit")` depende de inclusión explícita en el build; si Unity lo elimina (*shader stripping*), cae a `"Sprites/Default"` rompiendo la mezcla aditiva.

10. **Desfase arquitectónico en generador de plantillas del Editor**
    - **Ubicación:** [`GaltonScriptTemplates.cs`](../Assets/Editor/GaltonScriptTemplates.cs).
    - **Problema:** Al pulsar `"Create custom ball script"` en `GaltonEditorWindow`, genera una subclase de `BallBase` y reemplaza componentes del prefab (alterando `fileID` de `BallController`), en lugar de crear una subclase de `BallBehaviour` (`ScriptableObject`), que es el patrón utilizado por todas las bolas reales del proyecto. También usa `enumValueIndex` en lugar de `intValue` al asignar `SkillEffect.Custom`.

### 2.3 Severidad Media (Rendimiento, GC, fugas de eventos y bugs menores)

11. **Refrescos y alocaciones de string continuas con ventanas cerradas o sin cambios:**
    - [`BallBatchCard.RefreshTextIfChanged`](../Assets/Scripts/UI/BallBatchCard.cs): compara `cachedEffectChance == effectChance` (float exacto) mientras el *pity timer* crece cada frame → falla la caché en **cada frame**, alocando strings y reconstruyendo TMP.
    - [`PinWorkshopUI.Refresh`](../Assets/Scripts/UI/PinWorkshopUI.cs#L381) y [`BatchConfigurationUI.Refresh`](../Assets/Scripts/UI/BatchConfigurationUI.cs#L324): ejecutan todo el formateo UI en cada `MoneyChanged` / `ProgressChanged` incluso estando cerrados.
    - [`DistributionChart.AddResult`](../Assets/Scripts/UI/DistributionChart.cs#L39): actualiza las 9 etiquetas TMP y llama `SetVerticesDirty()` por cada aterrizaje aunque la ventana `Landings` esté cerrada.
    - [`ProgressionUI.Refresh`](../Assets/Scripts/UI/ProgressionUI.cs#L521): estando abierta solo la pestaña `Stats`, recalcula las 37 metas y las 6 probabilidades de cápsula en cada `MoneyChanged`.
    - [`RewardCollection.Pool`](../Assets/Scripts/Progression/RewardCollection.cs#L156): aloca `List`/`HashSet` y recorre cuadráticamente todas las gachas en cada consulta (`Remaining`, `CanOpen`, `Chance`).
    - [`SkillTreeLines.LateUpdate`](../Assets/Scripts/UI/SkillTreeLines.cs#L41): marca `SetVerticesDirty()` cada frame cuando el árbol está abierto y hay enlaces activos; conviene aislar en un sub-`Canvas` propio si aún no lo está.

12. **Trabajo innecesario por frame y en rutas calientes:**
    - [`GamePresentation.Update()`](../Assets/Scripts/UI/GamePresentation.cs#L473-L475) ejecuta `GetComponentInParent<TMP_InputField>()` e `<InputField>()` cada frame mientras haya cualquier botón seleccionado en `EventSystem`.
    - [`Pin.RefreshModifierSymbol()`](../Assets/Scripts/Board/Pin.cs#L418-L448) ejecuta `GetComponent<Renderer>()` y reasigna propiedades de material TMP al terminar cada impacto y en cada evento de hover; además `Awake`, `SetModifier` y `RestoreState` lo invocan dos veces seguidas (directo + vía `RefreshColor`).
    - **Ausencia de Object Pooling para bolas:** `BallSpawner` usa `Instantiate`/`Destroy` por cada bola (hasta cientos por minuto bajo `Overclock` + `Dupliball` + `Ghost`), y `BallController.MoveTo` crea nuevas corrutinas por cada fila.
    - **Tormenta de eventos en mejoras masivas:** [`GaltonBoard.TryUpgradeSmart`](../Assets/Scripts/Board/GaltonBoard.cs#L285) llama `TrySpendMoney` dentro del bucle (hasta `200` `MoneyChanged` en un solo clic).

13. **Fugas o conflictos de componentes UI:**
    - [`BatchConfigurationUI.OnDestroy()`](../Assets/Scripts/UI/BatchConfigurationUI.cs#L550) no elimina los listeners añadidos en `Button.onClick` durante `Initialize()`. Además, la rama de slot dividido en `Refresh()` (L345–364) omite actualizar el color del texto/botón cuando está bloqueado.
    - [`SkillNodeUI`](../Assets/Scripts/UI/SkillNodeUI.cs): el clic dispara `Select()` dos veces (por `button.onClick` y por `OnPointerClick`), y al acabar `PlayPurchaseCelebration()` omite restaurar `localScale` cuando `motion != null`, compitiendo ambos `Update()` durante la animación.
    - [`ProgressionUI.CloseAll()`](../Assets/Scripts/UI/ProgressionUI.cs#L502) no detiene `AnimateCapsuleOpening` (`StopAllCoroutines()`), pudiendo solaparse si se cierra y reabre rápido.
    - [`GaltonEffects.PlaySlot()`](../Assets/Scripts/Visuals/GaltonEffects.cs#L373) y [`BallSpawner.IsGhostBall()`](../Assets/Scripts/Balls/BallSpawner.cs#L439) identifican tipos especiales por subcadenas `"Golden"` y `"Ghost"` en `Title` en lugar de una propiedad de `BallBehaviour`.
    - [`BallVisualEffects.UpdateVisuals()`](../Assets/Scripts/Visuals/BallVisualEffects.cs#L136) divide `Log10(Clamp(v, 0, 10000) + 1)` entre `2f` en lugar de `4f`, saturando el brillo máximo ya en `$99`.
    - [`SoundManager.PlayPinHitInternal()`](../Assets/Scripts/Audio/SoundManager.cs#L250) indexa `pinHeavyClips` solo por `row % 6`, congelando el valor inicial de `hasModifier` en esa fila.

14. **Persistencia, Estáticos y Editor:**
    - [`SaveSystem.SaveNow()`](../Assets/Scripts/Economy/SaveSystem.cs#L238) usa `File.Delete` seguido de `File.Move`, creando una mínima ventana no atómica ante fallos del SO; `autosaveTimer` escribe cada `30s` incluso si `dirty == false`, y el campo `version = 1` no se comprueba al cargar.
    - Registros estáticos sin `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` (`BallBase.ActiveBalls`, `BallController.ActiveControllers`, `BallVisualEffects.activeLights`, `BouncyBallySettings.current`) retendrían estado si se desactiva Domain Reload en Editor.
    - [`GaltonEditorWindow.DrawOptionalScript()`](../Assets/Editor/GaltonEditorWindow.cs#L483) crea y destruye un `Editor` temporal en cada `OnGUI` (en lugar de `CreateCachedEditor` como `BallDefinitionInspector`).

---

## 3. Guía de Mantenimiento y Extensión

### 3.1 Cómo añadir contenido nuevo sin romper dependencias

| Qué añadir | Procedimiento seguro paso a paso | Precauciones críticas |
|---|---|---|
| **Nueva Bola (`BallDefinition` + `BallBehaviour`)** | 1. Si requiere lógica propia, crear subclase de [`BallBehaviour`](../Assets/Scripts/Balls/BallBehaviour.cs) en `Assets/Scripts/Balls/Behaviors/` con `[CreateAssetMenu]` (no usar `GaltonScriptTemplates` para `BallBase`).<br>2. Crear el `.asset` de comportamiento en `Assets/Balls/Behaviors/`.<br>3. En `Tools/Bouncy Bally/Editor` (pestaña `Balls`) crear/duplicar la `BallDefinition` dentro de `Assets/Resources/ExtraBalls/` (clonará `Ball.prefab` automáticamente).<br>4. Asignar su `CustomBehavior` y crear su skill `UnlockBall` si no es `RandomOnly`.<br>5. Ejecutar **`Sync catalogs`** y **`Sync scene`** en `GaltonEditorWindow`. | **No poner `"Ghost"` en `Title`** salvo que se desee duplicación sin límite de un uso; si es `RandomOnly`, verificar que `Prefab` no sea `null` y ajustar `appearanceChance`. |
| **Nueva Habilidad (`SkillDefinition`)** | 1. Usar pestaña `Tree` → `Create Child Skill` o pestaña `Skills` en `GaltonEditorWindow` (o importar vía `python3 Tools/excel_sync.py import`).<br>2. Configurar `Effect`, `TargetBalls`/`UnlockEffect`, `costGrowth`, `position` y `prerequisite` evitando ciclos.<br>3. Si se añade un nuevo valor a `SkillEffect`, colocarlo `>= 27` (sin tocar `0..15` ni `18..26` y actualizar `GameManager`, `SkillDefinition`, `GaltonEditorWindow` y `Tools/excel_sync.py`).<br>4. Ejecutar **`Sync scene`** para generar y cablear el `SkillNodeUI` en `Mayne.unity`. | No insertar nuevos `SkillEffect` dentro de los rangos `19..23` (`IsAutoBatchSkill`) ni `24..26` (`IsBatchEffectSkill`), ni mover los existentes antes de `11` (`Custom`). |
| **Nuevo Modificador de Pin (`PinModifierDefinition`)** | 1. Crear asset en `Assets/Modifiers/` desde `GaltonEditorWindow` (pestaña `Pins`) garantizando `id` único.<br>2. Si añade efecto nuevo en `PinModifierEffect`, asignar valor explícito `>= 16` e implementar su rama en [`Pin.ResolveContactBonus`](../Assets/Scripts/Board/Pin.cs#L154) (y en `BallController.Traverse` si afecta velocidad o clonación).<br>3. Añadir al menos un `RewardDefinition` que lo otorgue dentro de una `GachaDefinition`.<br>4. Ejecutar **`Sync catalogs`**. *(No hace falta editar la escena: `PinWorkshopUI` clona la fila automáticamente).* | **Peligro de colisión en enum:** `PinModifierEffect` mezcla valores implícitos (`0..9`) con explícitos (`Magnet = 10..15`). Nunca añadir elementos antes de `Magnet` sin explicitar su número. |
| **Nueva Meta (`ChallengeDefinition`) o Gacha (`GachaDefinition`)** | 1. Crear en `Assets/Goals/` o `Assets/Gacha/` con `id` único no vacío (para metas se puede usar `Tools/excel_sync.py`).<br>2. Enlazar `RewardDefinition`s únicas en `gacha.rewards` (garantizar `amount > 0` y `weight > 0` incluso para `Modifier`/`UnlockBall`).<br>3. Ejecutar **`Sync catalogs`**. *(`ProgressionUI` clonará las filas nuevas al arrancar).* | En `ChallengeMetric`, **preservar los valores enteros `0..5`** usados por assets antiguos y mantener sincronizado `Tools/excel_sync.py`. |
| **Nuevo Efecto de Tanda (`BatchEffectDefinition`)** | 1. Crear `.asset` en `Assets/Effects/` desde pestaña `Effects`.<br>2. Si añade nuevo `BatchEffectType`, actualizar `IsTimed`, `BallSpawner`, `BatchConfigurationUI.BuildEffectExplanation` y `SoundManager`.<br>3. Añadir manualmente una entrada `EffectChoice` en `BatchConfigurationUI` dentro de `Mayne.unity` (no se clona en runtime como las metas o módulos). | A diferencia de Workshop/Goals/Gachas, `BatchConfigurationUI.effectChoices` requiere cableado manual en escena para un nuevo efecto. |

### 3.2 Configuraciones Críticas que Deben Mantenerse Intactas

| Configuración / Contrato | Valor o Ubicación Exacta | Consecuencia si se altera |
|---|---|---|
| **Escena única en Build** | `Assets/Scenes/Mayne.unity` en `ProjectSettings/EditorBuildSettings.asset` | `GaltonSceneBuilder` y las búsquedas de escena operan sobre la escena activa. |
| **Rutas `Resources` fijas** | `Assets/Resources/BouncyBallySettings.asset` (`"BouncyBallySettings"`), `Assets/Resources/ExtraBalls/` (`"ExtraBalls"`), `Roboto-Bold SDF` | Falla el arranque de `GameManager` y desaparecen las 11 bolas extra al cargar. |
| **Orden de ejecución (`[DefaultExecutionOrder]`)** | `GameManager` (`-200`), `GaltonBoard` (`-100`), resto (`0`), `GamePresentation` (`+200`) | `NullReferenceException` en `Awake`/`Start` o carga de partida antes de inicializar UI/tablero. |
| **Interacción de Pines** | `CircleCollider2D` (`m_IsTrigger = 1`, `radius = 1.2`) en `Assets/Prefab/Pin.prefab` + `Physics2DRaycaster` en `Main Camera` | Los pines dejan de responder a hover/clic en el tablero y en Pin Workshop. |
| **Nombres exactos buscados por `Transform.Find`** | `"Symbol"` bajo `BallBatchCard.identity`; `"ModifierSymbol"` en `Pin.prefab`; `"Preview"`/`"Label"` en `PinWorkshopUI.moduleRows`; `"Progress"`/`"Claim"` en `ProgressionUI.rows`; `"Box"`/`"Odds"`/`"Open"` en `ProgressionUI.boxes`; `"Constructor hat"` en `ConstructorBallBehaviour` | Los elementos clonados o las tarjetas pierden sus textos, iconos o referencias visuales en runtime. |
| **Tags y Layers (`TagManager.asset`)** | `Tags: []`, Layers por defecto (`Default`..`UI`) | Sin tags personalizados actualmente; mantener pines y UI separados por `Physics2DRaycaster` vs `GraphicRaycaster`. |
| **Input System** | `activeInputHandler: 1` (`ProjectSettings.asset`) | Si se pasa a `0` (Legacy only), el `InputSystemUIInputModule` de `EventSystem` deja de funcionar. |

### 3.3 Lista Consolidada `[Configurado en Inspector / Pendiente de verificar]`

1. **`Mayne.unity` — 16 slots `AudioClip` en `SoundManager`:** Actualmente todos `null` en la escena (el audio funciona con el sintetizador procedural); si se asignan clips externos en el Inspector, verificar el balance de ganancia con `PlayClip`.
2. **`Mayne.unity` — `SpriteRenderer.drawMode` en `Slot 1..9`:** Pendiente de verificar en el Inspector si usan `Sliced`/`Tiled` para que `SlotView.Setup` (`plate.size`) escale visualmente cada placa al cambiar el ancho de columnas.
3. **`Mayne.unity` — Integridad de `Canvas/Skill Tree/Viewport/Tree` (`107` `SkillNodeUI`) y `GaltonEffects.floatingLabels` (`128` `TextMeshPro`):** Cableados actualmente sin nulos; cualquier edición manual de jerarquía en escena sin `GaltonSceneBuilder.Sync()` requiere revalidar sus índices y sub-objetos.
4. **`Mayne.unity` — Capas de render / `Canvas` de `SkillTreeLines`:** Pendiente de verificar en el Inspector si `Connections` reside en un `Canvas` propio o comparte `Canvas` con los `107` `SkillNodeUI` (clave para aislar el rebuild por frame de `SetVerticesDirty()`).
5. **`Assets/Settings/InputSystem_Actions.inputactions`:** Referenciado en `EditorBuildSettings.asset`, no utilizado en `Mayne.unity` (que usa `DefaultInputActions` en `EventSystem`). Verificar antes de eliminarlo o sustituirlo.

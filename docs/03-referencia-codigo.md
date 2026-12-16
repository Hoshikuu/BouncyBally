# 03. Documentación Completa de Scripts, Clases y Funciones

> **Versión:** Exhaustiva (los **45 scripts propios** — `5.088` líneas totales) | [Ver mapa Ejecutivo + Técnico](ejecutivo-tecnico/03-referencia-codigo.md) | [Volver al Índice](README.md)

**Convención global verificada:** Ninguno de los 45 scripts declara `namespace`; todos los tipos pertenecen al espacio de nombres global (`Assembly-CSharp` o `Assembly-CSharp-Editor`).

---

## Índice de Módulos (9 Módulos / 45 Scripts)

| # | Módulo / Carpeta | Scripts | LOC |
|---:|---|---:|---:|
| 1 | [Economy (`Assets/Scripts/Economy/`)](#módulo-1-economy-assetsscriptseconomy) | 2 | 553 |
| 2 | [Board (`Assets/Scripts/Board/`)](#módulo-2-board-assetsscriptsboard) | 4 | 492 |
| 3 | [Balls (`Assets/Scripts/Balls/`)](#módulo-3-balls-assetsscriptsballs) | 5 | 615 |
| 4 | [Progression (`Assets/Scripts/Progression/`)](#módulo-4-progression-assetsscriptsprogression) | 8 | 354 |
| 5 | [Skills (`Assets/Scripts/Skills/`)](#módulo-5-skills-assetsscriptsskills) | 3 | 239 |
| 6 | [UI (`Assets/Scripts/UI/`)](#módulo-6-ui-assetsscriptsui) | 16 | 1.559 |
| 7 | [Audio (`Assets/Scripts/Audio/`)](#módulo-7-audio-assetsscriptsaudio) | 2 | 208 |
| 8 | [Visuals (`Assets/Scripts/Visuals/`)](#módulo-8-visuals-assetsscriptsvisuals) | 3 | 443 |
| 9 | [Editor (`Assets/Editor/`)](#módulo-9-editor-assetseditor) | 2 | 625 |

---

## Módulo 1: Economy (`Assets/Scripts/Economy/`)

### `GameManager.cs`
- **Archivo y clases:** [`Assets/Scripts/Economy/GameManager.cs`](../Assets/Scripts/Economy/GameManager.cs) (`422` líneas) — contiene `public static class GaltonNumbers` y `[DefaultExecutionOrder(-200)] public class GameManager : MonoBehaviour`.
- **`GaltonNumbers` (C# puro):**
  - `Units`: `{"", "K", "M", "B", "T", "Qa", "Qi"}`.
  - `NonNegative(double v)`: devuelve `0d` si `NaN` o `< 0d`; `double.MaxValue` si `+Infinity`; `v` en otro caso.
  - `Format(double v)`: retorna `"0"` si `NaN`, `"INF"` si `Infinity`; escala por `1000d` hasta `Qi`, usando `"0.##E+0"` si excede `Qi` y truncando a 2 decimales con `CultureInfo.InvariantCulture`.
- **`GameManager` — Responsabilidad:** Autoridad central de economía, ingresos/minuto en ventana de `60s`, mejoras globales y por bola, stats del Auto Batch, efectos de tanda, suerte (`Luck`), buff `Pulse`, recompensas Gacha, habilidades, sistema completo de Prestigio (4 requisitos, rango, multiplicador global y de costes, 4 mejoras permanentes e hitos) y serialización.
- **Estado y propiedades clave:**
  - Singleton: `public static GameManager Instance { get; private set; }`.
  - `[SerializeField]`: `money`, `globalUpgrades` (`BallUpgradesSaveData`), `board`, `moneyText`, `tree`, `inventory`, `progression`, `collection`, `spawner`.
  - Propiedades públicas: `Money`, `MoneyText`, `IncomePerMinute`, `LastBatch`, `RunEarned`, `PinTweakerUnlocked`, `WorkshopUnlocked`, `UnlockedBatches` (`1`), `AutoBatchUnlocked`, `SplitBatches`, `Settings`, `Board`, `Tree`, `Inventory`, `Progression`, `Collection`, `PrestigeCount`, `PrestigeShards`, `TotalPrestigeShardsEarned`, `PrestigeUpgradeLevels` (`int[4]`), `RunSkillLevelsPurchased`, `CurrentBoardRows`, `UnlockedBallCount`.
  - Propiedades de Prestigio: `PrestigeRunThreshold`, `PrestigeMinSkillLevels`, `PrestigeMinUnlockedBalls`, `PrestigeMinBoardRows`, `MeetsPrestigeMoney`, `MeetsPrestigeSkills`, `MeetsPrestigeBalls`, `MeetsPrestigeRows`, `MeetsPrestigeRequirements`, `PendingPrestigeShards`, `NextShardThreshold`, `PendingPrestigeCores`, `CanPrestige`, `PrestigeMultiplier`, `PrestigeCostMultiplier`.
  - Eventos: `public event Action ProgressChanged;`, `public event Action MoneyChanged;`.
- **Callbacks Unity:** `Awake()` (Singleton, `BallPlans.Reset()`, `BouncyBallySettings.Current`, `ApplyRunStartDefaults()`, inicializa `Progression` y `Collection`), `Start()`, `OnDestroy()`, `Update()` (limpia muestras `>= 60f` de `income` e interpola `displayedMoney` con `1 - Exp(-10 * unscaledDeltaTime)` o salta directo con `ReducedMotion`).
- **Métodos principales:**
  - Economía y flujo: `TrySpendMoney(cost)`, `AddMoney(amount)`, `ReportBatch(total)`, `TriggerPulse(source)`, `PulseFactor(ball)`.
  - Consultas de bola y Auto Batch: `IsBallUnlocked(type)`, `GetLuck(type)`, `BoostChance(baseChance, type)`, `GetBallValue(type)`, `GetBallCount(type)`, `GetBallSpeed(type)`, `GetPinBonus(type)`, `GetSlotBonus(type)`, `GetRewardFactor(type)`, `GetBaseCooldown(type)`, `GetCooldown(type)`, `GetAutoBatchValue()`, `GetAutoBatchCount()`, `GetAutoBatchSpeed()`, `GetAutoBatchCooldown()`, `GetAutoBatchRewardFactor()`.
  - Efectos y Skills: `IsBatchEffectUnlocked(e)`, `GetEffectChanceBonus(e)`, `GetEffectPowerLevel(e)`, `GetSkillCost(s, lv)`, `IsPrestigeUnlockedSkill(s)`, `CanApplySkill(s)`, `IsSkillAtCap(s)`, `ApplySkill(s)`.
  - Gacha: `CanGrantCollectionReward(r)`, `ApplyCollectionReward(r)`.
  - Prestigio y Reset: `GetProjectedPrestigeMultiplier(extraShards)`, `GetProjectedPrestigeCostMultiplier(extraShards)`, `GetPrestigeRankRoman(c)`, `GetPrestigeRankName(c)`, `GetPrestigeUpgradeMaxLevel(i)` (`[10, 5, 5, 10]`), `GetPrestigeUpgradeCost(i)`, `CanBuyPrestigeUpgrade(i)`, `TryBuyPrestigeUpgrade(index)`, `TryPrestige()`, `ResetFullSaveState()`.
  - Guardado: `ExportSaveState(d)`, `ImportSaveState(d)`, `ResolveBall(key)`, `ResolveEffect(id, fallback)`.
- **Fórmulas de Prestigio verificadas (`GameManager.cs`, L101–L130):**
```csharp
public double PrestigeRunThreshold => Math.Ceiling(50000d * Math.Pow(Math.Max(1d, PrestigeMultiplier), 1.90d)
    * Math.Pow(3.5d, Math.Min(PrestigeCount, 5)) * Math.Pow(1.12d, Math.Max(0, PrestigeCount - 5)));
public int PrestigeMinSkillLevels => Math.Min(220, 35 + PrestigeCount * 20);
public int PrestigeMinUnlockedBalls => Math.Min(10, 3 + (PrestigeCount + 1) / 2);
public int PrestigeMinBoardRows => Math.Min(7, 5 + PrestigeCount / 4);
public int PendingPrestigeShards => !MeetsPrestigeRequirements ? 0 : Math.Max(1,
    (int)Math.Ceiling((RawMoneyShards + RowBonusShards + runSkillLevelsPurchased / 20) * (1d + PrestigeUpgradeLevels[3] * 0.15d) - 1e-9d));
public double PrestigeMultiplier =>
    (1d + TotalPrestigeShardsEarned * 0.15d) * (1d + PrestigeCount * 0.20d) * (PrestigeCount >= 5 ? 1.5d : 1d);
public double PrestigeCostMultiplier => Math.Pow(Math.Max(1d, PrestigeMultiplier), 0.90d);
```

### `SaveSystem.cs`
- **Archivo y clases:** [`Assets/Scripts/Economy/SaveSystem.cs`](../Assets/Scripts/Economy/SaveSystem.cs) (`131` líneas) — DTOs `[Serializable]` (`BallUpgradesSaveData`, `FloatEntrySaveData`, `IntEntrySaveData`, `PinSaveData`, `GameSaveData`) + `public sealed class SaveSystem : MonoBehaviour`.
- **Responsabilidad:** Persistencia JSON en `Application.persistentDataPath/bouncybally_save.json` con autoguardado (`30s`), *debounce* (`3s` tras evento sucio), guardado en pausa/salida y borrado con reseteo completo.
- **Callbacks Unity:** `Awake()`, `Update()`, `OnApplicationPause(bool)`, `OnApplicationQuit()`, `OnDestroy()`.
- **Métodos:** `Initialize(gm, gb, sp, st)` (suscribe `OnStateDirty` a `ProgressChanged`, `MoneyChanged`, `Inventory.Changed`, `Progression.Changed`, `Collection.Changed`, `board.Changed`, `spawner.ConfigurationChanged`, `BallPlans.Changed`), `SaveNow(bool isAutosave = false)`, `TryLoad()` (restaura en orden: `game` → `BallPlans` → `Inventory` → `board` → `tree` → `spawner` → `Progression` → `Collection`), `DeleteSaveAndReset()`.

---

## Módulo 2: Board (`Assets/Scripts/Board/`)

### `GaltonBoard.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/GaltonBoard.cs`](../Assets/Scripts/Board/GaltonBoard.cs) (`165` líneas) — `[DefaultExecutionOrder(-100)] public class GaltonBoard : MonoBehaviour`.
- **Constantes y `[SerializeField]`:** `MaxRows = 8`, `rows` (`3`), `horizontalSpacing`, `verticalSpacing`, `topY`, `centerOnCamera`, `pinPrefab`, `slotViews`, `multipliers` (`{2, 1, 1, 2}`), `colorPalette`.
- **Propiedades y eventos:** `Rows`, `RequestedRows`, `Colors`, `Effects`, `CanExpand`, `public event Action Changed`.
- **Métodos:** `RequestExpansion()`, `NotifyPinUpgrade()`, `UpgradeSlots()`, `ResetRun(int extraRows = 0)`, `ApplyPendingExpansion()`, `ExportSaveState(d)`, `ImportSaveState(d, inv, cfg)`, `EndBatch(id)`, `GetPin(row, col)`, `GetRow(row)`, `GetPinRow(target)`, `GetCheapestUpgradablePin()`, `GetCheapestUpgradableRow()`, `TryUpgradeSmart(int max = 1)`, `TryUpgradeMaxAffordable(int safetyCap = 200)`, `GetRowCost(row)`, `CanUpgradeRow(row)`, `TryUpgradeRow(row)`, `NotifySlotLand(col)`, `GetPinPosition(row, col)`, `GetSlotPosition(col)`, `GetSpawnPosition(float margin = 1f)`, `GetMultiplier(column)`.

### `Pin.cs`
- **Archivo y clases:** [`Assets/Scripts/Board/Pin.cs`](../Assets/Scripts/Board/Pin.cs) (`200` líneas) — `public static class PinTuning` + `public class Pin : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler`.
- **`PinTuning`:** `MaxSteps = 4`, `StepSize = 0.05f`, `MinimumChance = 0.3f`, `MaximumChance = 0.7f`, `Cost(purchases, dir, first = 50000d, exp = 1.1d)` con fórmula cuadrática `first * exp^(purchases^2)` protegida por logaritmos contra overflow.
- **`Pin`:** Gestiona `rightChance`, `multiplierBonus`, `bonusPerLevel` (`0.1f`), `initialUpgradeCost` (`10f`), `upgradeCostMultiplier` (`1.6f`), `level`, `tuningStep`, `tuningPurchases`, `Modifier` (`PinModifierDefinition`) y `modifierSymbol` (`TMP_Text`).
- **Métodos:** `BindBoard`, `SetSelected`, `SetColorPalette`, `ForgetBatch`, `PlayImpact`, `IncreaseLevel`, `SetModifier`, `TuningCost(dir)`, `CanTune(dir)`, `TryTune(dir)`, `TryUpgrade()`, `GetEffectiveRightChance(row, index)` (aplica sesgo de `Magnet` hacia los bordes), `RollModifierChance(chanceMult, ball)`, `ResolveContactBonus(...)` (switch de los 16 `PinModifierEffect` con `biasSynergy` y `power`), `RestoreState(level, step, purchases)`, `OnPointerEnter`, `OnPointerExit`, `OnPointerClick` (selección/equipado, `Ctrl+Clic` máx, `Shift+Clic` fila, doble clic mejora).

### `PinModuleInventory.cs`
- **Archivo y clases:** [`Assets/Scripts/Board/PinModuleInventory.cs`](../Assets/Scripts/Board/PinModuleInventory.cs) (`86` líneas) — `public static class BallPlans` + `public class PinModuleInventory : MonoBehaviour`.
- **`BallPlans`:** Contador global con `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`, `event Action Changed`, `Count`, `Reset()`, `SetCount(v)`, `Add(amt)`, `TrySpend(amt)`.
- **`PinModuleInventory`:** Inventario 1-a-1 de módulos únicos (`owned`, `equipped`, `moduleLevels`), coste de mejora en planos (`1 + level`), potencia (`1 + 0.25 * level`), bono de chance (`0.03 * level`). Métodos: `Owns`, `GetModuleUpgradeLevel`, `GetUpgradePlanCost`, `GetModulePowerFactor`, `GetModuleChanceBonus`, `CanUpgradeModule`, `TryUpgradeModule`, `Grant`, `Available`, `Equip`, `ReleaseAll`, `ResetAll`, `RestoreEquip`, `ExportSaveState`, `ImportSaveState`, `FindDefinition`.

### `SlotView.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/SlotView.cs`](../Assets/Scripts/Board/SlotView.cs) (`41` líneas) — `public class SlotView : MonoBehaviour`.
- **Responsabilidad:** Renderiza el texto `"x" + Format(multiplier)`, ajusta dimensiones de placa `SpriteRenderer.size`, aplica color de contraste (`GaltonTheme.TextColorFor`) y anima el rebote al aterrizar (`PlayLand(bool isEdge)`).

---

## Módulo 3: Balls (`Assets/Scripts/Balls/`)

### `BallBase.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallBase.cs`](../Assets/Scripts/Balls/BallBase.cs) (`76` líneas) — `[RequireComponent(typeof(SpriteRenderer))] public class BallBase : MonoBehaviour`.
- **Responsabilidad:** Estadísticas en vuelo (`baseValue`, `multiplierBonus`, `gainFactor`, `alpha`, `SpeedMultiplier`, `VisualValue`, `HasTouchedPin`, `HasDuplicated`, `Definition`, `Appearance`), registro estático `ActiveBalls`, animación de aparición/duplicación en `Update()` y evento `VisualChanged(Color, Color, double)`.
- **Métodos:** `MarkPinTouched`, `MarkDuplicated`, `SetDefinitions`, `SetIdentityColor`, `Configure`, `CaptureRestingScale`, `Setup`, `SetupDuplicate`, `RollContacts`, `Direction`, `Contact`, `Resolve`, `AddPinBonus`, `ComputeReward`, `UpdateVisualValue`.

### `BallBehaviour.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallBehaviour.cs`](../Assets/Scripts/Balls/BallBehaviour.cs) (`72` líneas) — `public enum BallSpecialKind` (`0..11`) + `[CreateAssetMenu] public class BallBehaviour : ScriptableObject`.
- **Responsabilidad:** Clase única data-driven que implementa los 11 comportamientos especiales (`Basket`, `Beach`, `Ghost`, `Golden`, `Steel`, `Trick`, `Gambler`, `Sticky`, `Marble`, `Chemical`, `Constructor`) mediante parámetros serializados y despacho por `specialKind`.
- **Propiedades y métodos:** `CanMultiDuplicate` (`Ghost`), `HasHeavyLanding` (`Steel` o `speedFactor <= 0.35f`), `HasCustomSpark`, `TraitTag`, `OnSetup`, `OverrideDirection`, `ModifyPinBonus`, `ModifyReward`, `RollContacts`, `PlayLandingEffect`, `OnPinContact` (lógica de `Chemical` sobre `ActiveBalls`), `ResolveLanding` (lógica de `Gambler`, `Constructor` y `Marble`), `PlayPinHitEffect`.

### `BallController.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallController.cs`](../Assets/Scripts/Balls/BallController.cs) (`115` líneas) — `[RequireComponent(typeof(BallBase))] public class BallController : MonoBehaviour`.
- **Responsabilidad:** Corrutina `Traverse()` de descenso fila por fila, decisión izquierda/derecha, aplicación de `Accelerator`/`Gravity`, múltiples contactos (`Sticky` + `BouncyRage`), clonación por `Mirror`, `MoveTo(target, bounce)` (caída cuadrática al pin `0` y arcos Bézier cuadráticos entre filas), resolución de aterrizaje, pago a `GameManager.AddMoney` y destrucción al completar.

### `BallDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallDefinition.cs`](../Assets/Scripts/Balls/BallDefinition.cs) (`37` líneas) — `[CreateAssetMenu] public class BallDefinition : ScriptableObject`.
- **Campos y enum:** `BallRule` (`Standard`, `Alternating`, `Pulse`), `customBehavior` (`BallBehaviour`), `RandomOnly` (delegado a `customBehavior.randomOnly`), `title`, `description`, `prefab`, `startsUnlocked`, `startingValue`, `startingCount`, `startingSpeed`, `batchCooldown`, `displayColor`, `symbol`.

### `BallSpawner.cs`
- **Archivo y clases:** [`Assets/Scripts/Balls/BallSpawner.cs`](../Assets/Scripts/Balls/BallSpawner.cs) (`315` líneas) — `public enum BallBatchPhase`, `public sealed class BallBatchState` y `public class BallSpawner : MonoBehaviour`.
- **`BallBatchState`:** FSM pura (`Ready` → `Dropping` → `CoolingDown` → `Ready`) con `TryBegin`, `CompleteBall`, `AddExtraBall`, `Advance`.
- **`BallSpawner`:** Gestiona `4` tandas manuales (simples o divididas A/B) + `Auto Batch` (índice `4`), sustitución aleatoria por bolas `RandomOnly`, disparo de `BatchEffectDefinition` (`Dupliball`, `BouncyRage`, `Overclock`) con *pity timer*, duplicación hasta `MaxCloneDepth = 4` y serialización.
- **Eventos:** `ConfigurationChanged`, `BatchCompleted`, `BallLanded`.
- **Métodos clave:** `IsBatchUnlocked`, `IsBatchSplit`, `GetBall`, `GetSecondaryBall`, `GetState`, `GetBatchBallCount`, `GetBatchCooldown`, `ToggleAutoBatch`, `ToggleGamblerBall`, `AssignBall`, `CanLaunch`, `TryLaunch`, `SpawnBatch`, `SpawnBallInstance`, `RecordResult`, `BallFinished`, `GetAvailableEffects`, `AssignBatchEffect`, `GetEffectChance`, `GetSpeedMultiplier`, `GetRechargeMultiplier`, `GetRageBounces`, `GetRageTriggerBoost`, `NotifyPinHit`, `TrySpawnMirrorDuplicate`, `CancelAllActiveBalls`, `ResetForPrestige`, `ExportSaveState`, `ImportSaveState`.

---

## Módulo 4: Progression (`Assets/Scripts/Progression/`)

### `BatchEffectDefinition.cs` (`38` LOC)
- `public enum BatchEffectType { Dupliball = 0, BouncyRage = 1, Overclock = 2 }`.
- `ScriptableObject` con identidad (`id`, `title`, `symbol`, `color`, `startsUnlocked`), probabilidades (`baseChance`, `pityGainPerSecond`, `maxEffectiveChance`), `duration` y parámetros por efecto (`extraBounces`, `extraBounceTriggerBoost`, `duplicateGainFactor`, `duplicateAlpha`, `overclockSpeedMultiplier`, `overclockRechargeMultiplier`).

### `BouncyBallySettings.cs` (`57` LOC)
- Singleton de catálogo cargado vía `Resources.Load<BouncyBallySettings>("BouncyBallySettings")`. Contiene arrays maestros (`balls`, `skills`, `modifiers`, `challenges`, `gachas`, `batchEffects`), parámetros de `Auto Batch`, inicio/tablero, `Tree and UI`, `Pin Tweaker`, `Efectos` y `Shared Sprites` (`discSprite`, `glowSprite`).

### `ChallengeDefinition.cs` (`22` LOC)
- `public enum ChallengeMetric` (`0..14`: `Earned`, `BatchValue`, `ManualBatches`, `EdgeRatio`, `CompletedBatches`, `DistinctModules`, `UnlockedBalls`, `SkillLevels`, `UnlockedBatches`, `BoardRows`, `PrestigeCount`, `EdgeLandings`, `TotalPinLevels`, `UnlockedBatchEffects`, `SplitBatches`).
- Define `id`, `title`, `description`, `metric`, `target`, `minimumSamples`, `tickets`, `requiredSkill`.

### `GachaDefinition.cs` (`14` LOC)
- `[MovedFrom(..., sourceClassName: "CapsuleDefinition")] public class GachaDefinition : ScriptableObject`. Define `id`, `title`, `color`, `ticketCost`, `requiredSkill`, `rewards`.

### `PinModifierDefinition.cs` (`23` LOC)
- `public enum PinModifierEffect` (`0..9` implícitos + `10..15` explícitos: `Magnet = 10`..`Jackpot = 15`). Define `id`, `title`, `symbol`, `description`, `icon`, `color`, `effect`, `amount`, `chance`, `hitThreshold`, `biasSynergy`.

### `ProgressionSystem.cs` (`97` LOC)
- Incluye `public class ProgressionSystem : MonoBehaviour` e `internal static class ProgressionCatalog` (`Finite`, `Contains`, `HasSkill`, `InvokeSafe`, `Unique`).
- Registra métricas de la *run* (`NotifyModuleUse`, `NotifyEarned`, `NotifyBatch`), evalúa las `37` metas (`Value`, `CanClaim`, `Claim`), gestiona `Tickets` (`Cores`), y exporta/importa JSON (`ExportSaveState`, `ImportSaveState`).

### `RewardCollection.cs` (`83` LOC)
- `public class RewardCollection : MonoBehaviour`. Gestiona el pool sin reemplazo de las `6` cápsulas (`Remaining`, `CanAffordWithTickets`, `CanOpen`, `FillRemainingTitles`, `Chance`, `TryOpen` con Fisher-Yates y pesos ajustados por `Luck`, `ExportSaveState`, `ImportSaveState`, `ResetAll`).

### `RewardDefinition.cs` (`20` LOC)
- `public enum CollectionRewardEffect` (`0..9`: `Modifier`, `BallValue`, `RewardFactor`, `PinBonus`, `SlotBonus`, `UnlockBall`, `LuckBonus`, `CooldownBoost`, `BallSpeed`, `BonusPlans`). Define `id`, `title`, `description`, `effect`, `modifier`, `ball`, `amount`, `weight`.

---

## Módulo 5: Skills (`Assets/Scripts/Skills/`)

### `SkillAction.cs` (`8` LOC)
- `public abstract class SkillAction : ScriptableObject` con `CanApply(GameManager, SkillDefinition)` y `abstract Apply(GameManager, SkillDefinition)` para extensiones `SkillEffect.Custom`.

### `SkillDefinition.cs` (`102` LOC)
- `public enum SkillEffect` (`0..15`, `18..26`). Define metadatos, alcance (`targetBalls`, `unlockBall`, `targetEffect`, `unlockEffect`, `customAction`), progresión (`amountPerLevel`, `firstCost`, `costGrowth`, `maxLevel`) y posición/prerrequisito en grafo (`position`, `prerequisite`, `prerequisiteLevel`).
- Métodos: `CostAt(level)`, `Details(level, complete, board)` (incluye coste con descuento de Prestigio vía `GameManager.Instance.GetSkillCost`), `DisplaySymbol()`.

### `SkillTreeController.cs` (`129` LOC)
- Singleton de escena para el árbol de `109` habilidades. Inicializa `nodeViews`, `connections` (`SkillTreeLines`) y `drag` (`UIDragArea`); sincroniza desbloqueos permanentes por Prestigio (`SyncPrestigeUnlocks`), visibilidad progresiva (`SyncNodeVisibility`), selección (`Select`), compra (`Buy` / `BuySelected`), refresco UI y persistencia (`ExportSaveState` / `ImportSaveState`).

---

## Módulo 6: UI (`Assets/Scripts/UI/`)

| Script | LOC | Clase(s) / Base | Responsabilidad y métodos principales |
|---|---:|---|---|
| [`BallBatchCard.cs`](../Assets/Scripts/UI/BallBatchCard.cs) | 84 | `MonoBehaviour` | Tarjeta HUD de tanda (`0..3` manuales o `4` Auto Batch). Barra de progreso (`fillAmount`), refresco temporizado (`0.25s` / `0.08s`), pulso al pasar a `Ready`, texto de efecto activo/probabilidad. |
| [`BatchConfigurationUI.cs`](../Assets/Scripts/UI/BatchConfigurationUI.cs) | 197 | `MonoBehaviour` | Ventana modal no pausante para asignar bolas (simple o dividida A/B), elegir efecto de tanda (`OpenEffectPicker`, `PickEffect`), alternar `Gambler Ball` y mostrar tooltips al hacer hover (`UpdateHover`). |
| [`DistributionChart.cs`](../Assets/Scripts/UI/DistributionChart.cs) | 47 | `MaskableGraphic` | Histograma procedural de las últimas `128` bolas caídas por ranura (`AddResult`, `SetSlots`, `OnPopulateMesh`). |
| [`GaltonTheme.cs`](../Assets/Scripts/UI/GaltonTheme.cs) | 43 | `static class` | Paleta de colores del tema, carga de fuente `Roboto-Bold SDF`, acceso a sprites `Disc`/`Glow` de `BouncyBallySettings`, `StyleButton`, `TextColorFor` (contraste por luminancia), `ReadableTint` y `BranchColor`. |
| [`GamblingPanel.cs`](../Assets/Scripts/UI/GamblingPanel.cs) | 64 | `MonoBehaviour` | Modal de ruleta activado por `Gambler Ball` (`Spin`). Espera clic inicial, permite skip durante el giro (`Time.unscaledDeltaTime`), pondera sectores `x5`/`x10` por `Luck`, e incluye watchdog en `Update()` si `owner` es destruido. |
| [`GamePresentation.cs`](../Assets/Scripts/UI/GamePresentation.cs) | 350 | `MonoBehaviour` (`+200`) | Mediator UI principal (`Instance`). Gestiona menú principal, `Settings`, `Options`, `SkillTree`, `Workshop`, `BatchConfig`, `ProgressionUI` (Goals/Landings/Gacha), ventana completa de **Prestigio** (resumen de 4 requisitos, rango, 4 mejoras, aviso HUD animado `hudPrestigeNoticeButton`), atajos `1..4`, clic derecho y `Escape`, más botones de guardar/resetear partida. |
| [`OptionsUI.cs`](../Assets/Scripts/UI/OptionsUI.cs) | 73 | `MonoBehaviour` | Panel de opciones: toggle `ReducedMotion` (`BB_ReducedMotion`), sliders de SFX y Música, y controles del `MusicFolderPlayer` (`SetFolder`, `BrowseFolder`, `ReloadFolder`, `Play/Pause`, `Next/Prev`, `Shuffle`). |
| [`PinWorkshopUI.cs`](../Assets/Scripts/UI/PinWorkshopUI.cs) | 155 | `MonoBehaviour` | Taller de pines: 4 modos (`SmartFive`, `SinglePin`, `WholeRow`, `MaxBoard`) con `UIHoldRepeater`, botones `LEFT`/`RIGHT` de `PinTuning`, inventario dinámico (`UIListRow`) de módulos para equipar/retirar en pines, botón de mejora de módulo con `BallPlans` y acceso a Gacha. |
| [`ProgressionUI.cs`](../Assets/Scripts/UI/ProgressionUI.cs) | 187 | `MonoBehaviour` | Gestiona las 3 ventanas de datos (`Goals`, `Landings`, `Gacha`), instancia filas `UIListRow` dinámicamente desde `goalRowPrefab` y `boxRowPrefab`, actualiza probabilidades en tiempo real y ejecuta la animación de apertura de cápsula (`AnimateCapsuleOpening`). |
| [`RouletteWheel.cs`](../Assets/Scripts/UI/RouletteWheel.cs) | 40 | `MaskableGraphic` | Dibuja proceduralmente la ruleta de 10 sectores (`Multipliers = {0, 1, 5, 0, 1, 10, 1, 0, 5, 1}`), biseles y radios en `OnPopulateMesh`. |
| [`SkillNodeUI.cs`](../Assets/Scripts/UI/SkillNodeUI.cs) | 52 | `MonoBehaviour, IPointerClickHandler` | Nodo visual del árbol: selección, compra por doble clic, símbolo/icono, color por estado/rama, coordinación con `UIButtonMotion.SetRestingScale` y animación `PlayPurchaseCelebration`. |
| [`SkillTreeLines.cs`](../Assets/Scripts/UI/SkillTreeLines.cs) | 76 | `MaskableGraphic` | Dibuja curvas Bézier cúbicas entre prerrequisitos visibles, flechas direccionales y pulsos animados según zoom y flujo activo (`CanBuy`/`IsComplete`). |
| [`UIButtonMotion.cs`](../Assets/Scripts/UI/UIButtonMotion.cs) | 52 | `MonoBehaviour, IPointer*` | Resorte subamortiguado en botones (`196` instancias en escena), sonido de clic (`SoundManager.PlayButtonClick`) y evento `HoverChanged`. |
| [`UIDragArea.cs`](../Assets/Scripts/UI/UIDragArea.cs) | 91 | `MonoBehaviour, IDrag*, IScroll` | Paneo con inercia exponencial y zoom suavizado anclado al cursor (`Configure`, `Focus`, `ResetView`, `ClampPosition`, `ZoomChanged`). |
| [`UIHoldRepeater.cs`](../Assets/Scripts/UI/UIHoldRepeater.cs) | 35 | `MonoBehaviour, IPointer*` | Repite `onRepeat` tras `0.28s` iniciales cada `0.09s` mientras se mantiene pulsado el botón izquierdo. |
| [`UIListRow.cs`](../Assets/Scripts/UI/UIListRow.cs) | 13 | `MonoBehaviour` | Contenedor tipado de fila reutilizable (`button`, `icon`, `titleText`, `secondaryText`, `buttonLabel`) usado por prefabs de Goals, Gacha y Módulos. |

---

## Módulo 7: Audio (`Assets/Scripts/Audio/`)

### `MusicFolderPlayer.cs` (`124` LOC)
- Reproductor de carpeta externa (`.mp3`, `.ogg`, `.wav`) usando `UnityWebRequestMultimedia.GetAudioClip` sobre `file://`. Persiste volumen (`BB_MusicVolume`), shuffle (`BB_MusicShuffle`) y carpeta (`BB_MusicFolder`). Mantiene historial de hasta `64` pistas y avanza automáticamente al terminar cada pista.

### `SoundManager.cs` (`84` LOC)
- Singleton con `16` overrides opcionales `AudioClip` y síntesis procedural PCM (`44100 Hz`) cacheada en `clipCache` (`PlaySynth`, `PlayChord`, `PlaySweep`). Incluye escala pentatónica por fila y *throttling* (`0.035s` pines, `0.045s` slots, `0.015s` ticks de ruleta).

---

## Módulo 8: Visuals (`Assets/Scripts/Visuals/`)

### `BallVisualEffects.cs` (`95` LOC)
- Añade halo hijo (`"Ball outline"`), `TrailRenderer` cónico y hasta `24` luces `Light2D` simultáneas (`MaxActiveLights = 24`) en bolas activas, modulando intensidad, ancho y color al recibir `BallBase.VisualChanged` y al rebotar (`PlayBounce`).

### `GaltonColors.cs` (`44` LOC)
- `ScriptableObject` con gradientes para pines (`ForPin`), bolas (`ForBall`), estelas (`ForTrail`) y tabla de colores por potencia de 2 para ranuras (`ForSlot` / `FallbackColor`), además de `VisiblePinColor`.

### `GaltonEffects.cs` (`304` LOC)
- Gestor central de VFX: pools fijos de `32` `TextMeshPro` flotantes (`LabelState`), `10` `Light2D` (`FlashState`), `12` ondas expansivas (`RingState`), presupuesto por frame de `280` partículas (`150` para pines) y total de `900` (`ParticleLimit`) sobre `sparksSystem`.
- Controla post-procesado URP (`Bloom`, `ChromaticAberration`, `LensDistortion`, `Vignette`) vía `TriggerPostPulse`, bandera global `ReducedMotion` y camera shake no destructivo mediante `RenderPipelineManager.beginCameraRendering` / `endCameraRendering`.

---

## Módulo 9: Editor (`Assets/Editor/`)

### `GaltonEditorWindow.cs` (`414` LOC)
- Ventana `Tools/Bouncy Bally/Editor` con 9 pestañas (`Settings`, `Balls`, `Skills`, `Tree`, `Pins`, `Effects`, `Goals`, `Gachas`, `Rewards`), creación/duplicado/borrado seguro de assets, editor visual interactivo del árbol de habilidades (drag con snap `2.5%`, zoom, selección de prerrequisitos con detección de ciclos) y clase adjunta `BallDefinitionInspector` (`[CustomEditor(typeof(BallDefinition))]`) que muestra/crea el `BallBehaviour` inline.

### `GaltonSceneBuilder.cs` (`211` LOC)
- Menú `Tools/Bouncy Bally/Sync All`. Repara IDs únicos (`RepairIds`), rellena los arrays de `BouncyBallySettings.asset`, sincroniza los `109` nodos `SkillNodeUI` en `SkillTreeController` y las opciones de `BatchConfigurationUI` (`choices` y `effectChoices`) en `Mayne.unity`, y ofrece `DeleteAsset(Object)` limpiando referencias cruzadas antes de mover a papelera.

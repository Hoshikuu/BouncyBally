# 03. Documentación Completa de Scripts, Clases y Funciones

> **Versión:** Exhaustiva (los **61 scripts propios** — `13.951` líneas totales) | [Ver mapa Ejecutivo + Técnico](ejecutivo-tecnico/03-referencia-codigo.md) | [Volver al Índice](README.md)

**Convención global verificada:** Ninguno de los 61 scripts declara `namespace`; todos los tipos pertenecen al espacio de nombres global (`Assembly-CSharp` o `Assembly-CSharp-Editor`).

---

## Índice de Módulos (11 Módulos / 61 Scripts)

| # | Módulo / Carpeta | Scripts | LOC |
|---:|---|---:|---:|
| 1 | [Economy (`Assets/Scripts/Economy/`)](#módulo-1-economy-assetsscriptseconomy) | 3 | 1.367 |
| 2 | [Board (`Assets/Scripts/Board/`)](#módulo-2-board-assetsscriptsboard) | 5 | 1.436 |
| 3 | [Balls Core (`Assets/Scripts/Balls/`)](#módulo-3-balls-core-assetsscriptsballs) | 6 | 1.355 |
| 4 | [Balls Behaviors (`Assets/Scripts/Balls/Behaviors/`)](#módulo-4-balls-behaviors-assetsscriptsballsbehaviors) | 11 | 259 |
| 5 | [Balls Types (`Assets/Scripts/Balls/Types/`)](#módulo-5-balls-types-assetsscriptsballstypes) | 1 | 47 |
| 6 | [Progression (`Assets/Scripts/Progression/`)](#módulo-6-progression-assetsscriptsprogression) | 8 | 743 |
| 7 | [Skills (`Assets/Scripts/Skills/`)](#módulo-7-skills-assetsscriptsskills) | 3 | 569 |
| 8 | [UI (`Assets/Scripts/UI/`)](#módulo-8-ui-assetsscriptsui) | 14 | 4.357 |
| 9 | [Audio (`Assets/Scripts/Audio/`)](#módulo-9-audio-assetsscriptsaudio) | 2 | 920 |
| 10 | [Visuals (`Assets/Scripts/Visuals/`)](#módulo-10-visuals-assetsscriptsvisuals) | 3 | 1.093 |
| 11 | [Editor (`Assets/Editor/`)](#módulo-11-editor-assetseditor) | 5 | 1.847 |

---

## Módulo 1: Economy (`Assets/Scripts/Economy/`)

### `GaltonNumbers.cs`
- **Archivo y clase:** [`Assets/Scripts/Economy/GaltonNumbers.cs`](../Assets/Scripts/Economy/GaltonNumbers.cs) — `public static class GaltonNumbers` (C# puro, 49 líneas).
- **Responsabilidad:** Sanitizado de valores numéricos no negativos y formateo compacto legible de cifras económicas (`K`, `M`, `B`, `T`, `Qa`, `Qi`, notación científica).
- **Constantes:** `private static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi" };`.
- **Ciclo de vida de Unity:** Ninguno (clase estática pura).
- **Catálogo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static double NonNegative(double value)` | Devuelve `0d` si `NaN` o `< 0d`; `double.MaxValue` si `+Infinity`; `value` en otro caso. | Ninguno. | Invocado por `BallBase`, `GaltonColors`. |
| `public static string Format(double value)` | Retorna `"0"` si `NaN`, `"INF"` si `IsInfinity`. Reduce `magnitude` dividiendo entre `1000d` hasta `unit == 6`. Si `>= 1e21` usa `"0.##E+0"` (`InvariantCulture`); si no, `"#,##0.##"` o `"0.##" + Units[unit]`. | Asigna `string` en memoria gestionada. | Invocado por `GameManager`, `SlotView`, `SkillDefinition`, `SkillTreeController`, `SkillNodeUI`, `BatchConfigurationUI`, `GamePresentation`, `ProgressionUI`, `DistributionChart`, `PinWorkshopUI`, `BallBatchCard`, `GaltonEffects`, `GaltonEditorWindow`, `GaltonSceneBuilder`. |

---

### `GameManager.cs`
- **Archivo y clase:** [`Assets/Scripts/Economy/GameManager.cs`](../Assets/Scripts/Economy/GameManager.cs) — `[DefaultExecutionOrder(-200)] public class GameManager : MonoBehaviour` (952 líneas). Subtipos privados: `[Serializable] private class BallUpgrades` y `private struct IncomeSample`.
- **Responsabilidad:** Autoridad central de economía, ingresos/minuto en ventana deslizante de 60s, mejoras globales y por tipo de bola, estadísticas del Auto Batch, efectos de tanda, suerte (`Luck`), buff `Pulse`, recompensas Gacha, habilidades, Prestigio y guardado/reseteo global.
- **Variables y configuración clave:**
  - Singleton: `public static GameManager Instance { get; private set; }`.
  - `[SerializeField]` (configurados en `Mayne.unity`): `money`, `globalUpgrades`, `board` (`GaltonBoard`), `moneyText` (`TMP_Text`), `tree` (`SkillTreeController`), `inventory` (`PinModuleInventory`), `progression` (`ProgressionSystem`), `collection` (`RewardCollection`).
  - Propiedades públicas: `IncomePerMinute`, `LastBatch`, `Money`, `MoneyText`, `PinTweakerUnlocked`, `WorkshopUnlocked`, `UnlockedBatches` (`1`), `AutoBatchUnlocked`, `SplitBatches`, `Settings` (`BouncyBallySettings`), `Tree`, `Inventory`, `Progression`, `Collection`, `Board`, `RunEarned`, `BallValue`, `PrestigeCount`, `PrestigeShards`, `TotalPrestigeShardsEarned`, `PrestigeUpgradeLevels` (`int[4]`), y 20 propiedades calculadas de Prestigio (`PendingPrestigeShards`, `NextShardThreshold`, `PendingPrestigeCores`, `PrestigeMultiplier`, etc.).
  - Eventos C#: `public event Action ProgressChanged;`, `public event Action MoneyChanged;`.
  - Estado interno: `unlockedBalls` (`HashSet<BallDefinition>`), `ballUpgrades` (`Dictionary<BallDefinition, BallUpgrades>`), `displayedMoney`, `balanceDirty`, `income` (`Queue<IncomeSample>`), `recentIncome`, campos `autoBatch*`, `unlockedEffects`, `effectChanceBonus`, `effectPowerLevel`, `runSkillLevelsPurchased`, `pulseSource`, `pulseUntil`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L226–243): Garantiza Singleton (`Destroy(gameObject)` si duplicado), resetea `BallPlans.Reset()`, carga `BouncyBallySettings.Current`, inicializa dinero inicial + `PrestigeStartingMoney` y desbloqueos de prestigio, e inyecta dependencias en `Progression.Initialize` y `Collection.Initialize`.
  - `Start()` (L245–250): Iguala `displayedMoney = money`, ejecuta `DrawBalance()`.
  - `OnDestroy()` (L252–256): Limpia `Instance = null` si coincide.
  - `Update()` (L258–291): Expulsa muestras de `income` con `Time.time - sample.time >= 60f`; si `displayedMoney != money` interpola exponencialmente con `1 - Exp(-10 * unscaledDeltaTime)` (o salta instantáneamente si `GaltonEffects.ReducedMotion`) y actualiza `DrawBalance()`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void ReportBatch(double total)` | Actualiza `LastBatch = total`, llama `DrawBalance()` y actualiza `balanceDirty`. | Mutación visual de `moneyText`. | Llamado por `BallSpawner.BallFinished`. |
| `public double GetProjectedPrestigeMultiplier(int extraShards)` | Calcula `PrestigeMultiplier` proyectado para `PrestigeCount + 1` y `TotalPrestigeShardsEarned + max(0, extraShards)`. | Ninguno. | Llamado por `GamePresentation.RefreshPrestige`. |
| `public double GetSkillCost(SkillDefinition skill, int level)` | Retorna `0d` si `null`; si no, `Math.Max(1d, Math.Ceiling(skill.CostAt(level) * PrestigeSkillCostMultiplier))`. | Ninguno. | Llamado por `SkillTreeController.GetSkillCost`. |
| `public static string GetPrestigeRankRoman(int count)` | Mapea `0..5` a `"0", "I".."V"` o `"V+"`. | Ninguno. | Llamado por `GamePresentation.RefreshPrestige`. |
| `public static string GetPrestigeRankName(int count)` | Mapea `0..4+` a `"NOVICE"`, `"SPARK"`, `"MOMENTUM"`, `"AUTOMATION"`, `"CATALYST"`, `"SINGULARITY"`. | Ninguno. | Llamado por `GamePresentation.RefreshPrestige`. |
| `public void TriggerPulse(BallDefinition source)` | Fija `pulseSource = source` y `pulseUntil = Time.time + Settings.pulseDuration`. | Activa buff global temporal para otras bolas. | Llamado por `BallController.Traverse`. |
| `public double PulseFactor(BallDefinition ball)` | Si `Time.time < pulseUntil && pulseSource != ball` retorna `1d + pulseSource.RuleAmount`, si no `1d`. | Ninguno. | Llamado por `BallController.Traverse`. |
| `public bool CanGrantCollectionReward(RewardDefinition reward)` | Valida `id`, finitud de `amount` y reglas por `CollectionRewardEffect` (módulo no poseído, bola no desbloqueada, límites finitos). | Ninguno. | Llamado por `RewardCollection.Pool`. |
| `public void ApplyCollectionReward(RewardDefinition reward)` | Aplica efecto (`Inventory.Grant`, `globalUpgrades`, `unlockedBalls.Add`, `BallPlans.Add`) y dispara `ProgressChanged` + `MoneyChanged`. | Mutación permanente de run + eventos. | Llamado por `RewardCollection.TryOpen`. |
| `public void BindMoney(TMP_Text view)` | Asigna `moneyText`, llama `DrawBalance()` y actualiza `balanceDirty`. | Refresca texto en pantalla. | Hook público (sin invocadores actuales). |
| `private void DrawBalance()` | Formatea `"$X\n<size=16>$Y/min   Last +$Z</size>"` con `GaltonNumbers.Format` en `moneyText`. | Alocación de strings y rebuild TMP. | Llamado por `Start`, `Update`, `ReportBatch`, `BindMoney`, carga/reset. |
| `public bool TrySpendMoney(double cost)` | Valida `IsFinite(cost)`, `cost > 0`, `money >= cost`; descuenta `cost`, marca `balanceDirty`, dispara `MoneyChanged`. | Descuenta dinero y notifica UI/Save. | Llamado por `Pin`, `GaltonBoard`, `SkillTreeController`. |
| `public void AddMoney(double amount)` | Valida finitud y positividad; suma a `money`, `RunEarned`, `recentIncome`, llama `Progression?.NotifyEarned`, encola `IncomeSample`, dispara `MoneyChanged`. | Incrementa dinero/métricas y encola sample. | Llamado por `BallController.Traverse`. |
| `private static bool IsFinite(double value)` | `!double.IsNaN(value) && !double.IsInfinity(value)`. | Ninguno. | Interno de `GameManager`. |
| `public bool IsBallUnlocked(BallDefinition type)` | `type != null && (type.StartsUnlocked || unlockedBalls.Contains(type))`. | Ninguno. | Llamado por `SkillTreeController`, `BatchConfigurationUI`, `BallSpawner`, `ProgressionSystem`, `GameManager`. |
| `public float GetLuck(BallDefinition type = null)` | `Clamp(globalUpgrades.luck + type.luck + PrestigeLuckBonus, 0f, 3f)`. | Puede insertar entrada vacía en `ballUpgrades`. | Llamado por `BoostChance`, `GamblingPanel`, `RewardCollection`. |
| `public float BoostChance(float baseChance, BallDefinition type = null)` | `0f` si `<= 0`; si no `Clamp01(baseChance * (1f + luck) + luck * 0.03f)`. | Ninguno (vía `GetLuck`). | Llamado por `Pin`, `StickyBallBehaviour`, `BallSpawner`, `BatchConfigurationUI`. |
| `public double GetBallValue(BallDefinition type)` | `Max(0.1d, (type.StartingValue + global + local) * PrestigeValueMultiplier)`. | Inserta entrada en `ballUpgrades` si faltaba. | Llamado por `BallSpawner`, `BallBatchCard`, `BatchConfigurationUI`. |
| `public int GetBallCount(BallDefinition type)` | `Clamp(type.StartingCount + global + local + PrestigeBonusBalls, 1, 250)`. | Ídem. | Llamado por `BallSpawner`, `BallBatchCard`, `BatchConfigurationUI`. |
| `public float GetBallSpeed(BallDefinition type)` | `Clamp(type.StartingSpeed + global + local + PrestigeSpeedBonus, 0.1f, 10f)`. | Ídem. | Llamado por `BallSpawner`, `BatchConfigurationUI`. |
| `public double GetPinBonus(BallDefinition type)` | `global.pin + local.pin + PrestigePinBonus`. | Ídem. | Llamado por `BallSpawner`, `BatchConfigurationUI`. |
| `public double GetSlotBonus(BallDefinition type)` | `global.slot + local.slot + PrestigeSlotBonus`. | Ídem. | Llamado por `BallSpawner`. |
| `public double GetRewardFactor(BallDefinition type)` | `global.reward * local.reward * PrestigeMultiplier`. | Ídem. | Llamado por `BallSpawner`, `BatchConfigurationUI`. |
| `public float GetBaseCooldown(BallDefinition type)` | `type != null ? Clamp(type.BatchCooldown, 0.35f, 12f) : 2.5f`. | Ninguno. | Llamado por `GetCooldown`, `CanApplySkill`, `IsSkillAtCap`. |
| `public float GetCooldown(BallDefinition type)` | `reduction = Clamp(global + local + PrestigeCooldownBonus, 0f, 0.85f)`; retorna `Max(0.35f, base * (1f - reduction))`. | Inserta entrada en `ballUpgrades` si `type != null`. | Llamado por `BallSpawner`, `BallBatchCard`, `BatchConfigurationUI`, `GameManager`. |
| `public double GetAutoBatchValue()` | `Max(0.1d, (autoBatchBaseValue + global + autoBatchValue) * PrestigeValueMultiplier)`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`. |
| `public int GetAutoBatchCount()` | `Clamp(autoBatchBaseCount + autoBatchCount + PrestigeBonusBalls, 1, 250)`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`, `GameManager`. |
| `public float GetAutoBatchSpeed()` | `Clamp(autoBatchBaseSpeed + autoBatchSpeed + PrestigeSpeedBonus, 0.1f, 10f)`. | Ninguno. | Llamado por `BallSpawner`, `GameManager`. |
| `public float GetAutoBatchCooldown()` | `reduction = Clamp(autoBatchCooldown + PrestigeCooldownBonus, 0f, 0.8f)`; `Max(1f, base*(1-red) / PrestigeAutoBatchFireRateMultiplier)`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`, `GameManager`. |
| `public double GetAutoBatchRewardFactor()` | `global.reward * autoBatchMultiplier * PrestigeMultiplier`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`. |
| `public bool IsBatchEffectUnlocked(BatchEffectDefinition effect)` | `effect != null && (effect.startsUnlocked || unlockedEffects.Contains(effect))`. | Ninguno. | Llamado por `BallSpawner`, `GameManager`. |
| `public float GetEffectChanceBonus(BatchEffectDefinition effect)` | Consulta diccionario `effectChanceBonus` (`0f` por defecto). | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `GameManager`. |
| `public int GetEffectPowerLevel(BatchEffectDefinition effect)` | Consulta diccionario `effectPowerLevel` (`0` por defecto). | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `GameManager`. |
| `private BallUpgrades GetUpgrades(BallDefinition type)` | Obtiene o crea `BallUpgrades` en `ballUpgrades[type]`. | Mutación perezosa de diccionario. | Interno. |
| `public bool CanApplySkill(SkillDefinition skill)` | Verifica prerrequisitos operativos y topes duros de run (`250` bolas, `10f` velocidad, `0.8f`/`0.85f` cooldown, `2.5f` luck, `MaxBatches = 4`, etc.). | Ninguno. | Llamado por `SkillTreeController.CanBuy`. |
| `public bool IsSkillAtCap(SkillDefinition skill)` | Devuelve `true` si la estadística o desbloqueo objetivo alcanzó su tope máximo. | Ninguno. | Llamado por `SkillTreeController.IsComplete`. |
| `public void ApplySkill(SkillDefinition skill)` | Incrementa `runSkillLevelsPurchased`, ejecuta el `SkillEffect` correspondiente (incluyendo `board.RequestExpansion()`, `board.UpgradeSlots()`, `CustomAction.Apply`, o `ApplyBonus`) y dispara `ProgressChanged` + `MoneyChanged`. | Modifica estado global, tablero y dispara eventos. | Llamado por `SkillTreeController.BuySelected`. |
| `private static void ApplyBonus(BallUpgrades stats, SkillEffect effect, float amount)` | Aplica suma aditiva (`value`, `count`, `speed`, `pin`, `slot`, `cooldown`, `luck`) o multiplicativa (`reward`). | Muta `stats`. | Llamado por `ApplySkill`. |
| `public static int GetPrestigeUpgradeMaxLevel(int index)` | `0 -> 10`, `1 -> 5`, `2 -> 5`, `3 -> 10`, otro -> `1`. | Ninguno. | Llamado por `CanBuyPrestigeUpgrade`, `ImportSaveState`, `GamePresentation`. |
| `public int GetPrestigeUpgradeCost(int index)` | `baseCost = index < 2 ? 1 : 2`; retorna `baseCost * (PrestigeUpgradeLevels[index] + 1)`. | Ninguno. | Llamado por `CanBuyPrestigeUpgrade`, `GamePresentation`. |
| `public bool CanBuyPrestigeUpgrade(int index)` | Valida rango `[0..3]`, nivel `< MaxLevel` y `PrestigeShards >= Cost`. | Ninguno. | Llamado por `TryBuyPrestigeUpgrade`, `GamePresentation`. |
| `public bool TryBuyPrestigeUpgrade(int index)` | Gasta `PrestigeShards`, incrementa `PrestigeUpgradeLevels[index]`, activa `WorkshopUnlocked` si `index == 2`, dispara `ProgressChanged` + `MoneyChanged`. | Descuenta shards y dispara eventos. | Llamado por `GamePresentation.BuyPrestigeUpgrade`. |
| `public bool TryPrestige()` | Si `CanPrestige`: cancela bolas en vuelo (`FindFirstObjectByType<BallSpawner>()`), otorga shards/cores, incrementa `PrestigeCount`, reinicia run aplicando hitos/upgrades de prestigio, resetea `tree`, `inventory`, `board`, `progression.ResetRunMetrics()`, `spawner.ResetForPrestige()`, redibuja saldo y dispara eventos. | Reinicio completo de run preservando prestigio/módulos/cores. | Llamado por `GamePresentation.DoPrestige`. |
| `private bool AreAllTargetBallsAtLuckCap(SkillDefinition skill)` | `true` si hay >=1 `TargetBall` y todas tienen `luck >= 2.5f`. | Ninguno. | Llamado por `CanApplySkill`, `IsSkillAtCap`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta dinero, mejoras globales/por bola, desbloqueos, auto-batch, efectos y todo el bloque de prestigio. | Escribe en DTO `data`. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data)` | Restaura y sanitiza economía/prestigio, resuelve `BallDefinition` y `BatchEffectDefinition` por nombre/título/ID, limpia `income`/`pulse` y dispara eventos. | Restaura todo el estado económico y notifica. | Llamado por `SaveSystem.TryLoad`. |
| `public void ResetFullSaveState()` | Cancela bolas activas, borra prestigio/run a cero, llama `BallPlans.Reset()`, `tree.ResetLevels()`, `inventory.ResetAll()`, `board.ResetRun()`, `progression.ResetAll()`, `collection.ResetAll()`, `spawner.ResetForPrestige()`, redibuja y dispara eventos. | Borrado total de progreso. | Llamado por `SaveSystem.DeleteSaveAndReset`. |
| `private static BallUpgradesSaveData ToSaveData(string key, BallUpgrades source)` | Convierte `BallUpgrades` a DTO serializable. | Asigna DTO. | Llamado por `ExportSaveState`. |
| `private static BallUpgrades FromSaveData(BallUpgradesSaveData data)` | Reconstruye `BallUpgrades` sanitizando NaN/Inf (`reward >= 1d` si inválido). | Asigna `BallUpgrades`. | Llamado por `ImportSaveState`. |
| `private BallDefinition ResolveBall(string key)` | Busca coincidencia exacta (`name`, luego `Title`) en `Settings.balls`, `Resources.LoadAll<BallDefinition>("ExtraBalls")` y `BallSpawner.Balls`. | Puede cargar `Resources` y buscar en escena. | Llamado por `ImportSaveState`. |
| `private BatchEffectDefinition ResolveEffect(string id)` | Busca en `Settings.batchEffects` por `id` (`Ordinal`). | Ninguno. | Llamado por `ImportSaveState`. |

- **Lógica crítica (`GameManager.cs`, L85–143 — Fórmulas de Prestigio y Shards):**
```csharp
// Umbral mínimo de Ascensión: $2,500 ganados en la run actual (RunEarned)
public int BasePendingPrestigeShards =>
    RunEarned < 2500d ? 0 : Math.Max(1, (int)Math.Floor(Math.Pow(RunEarned / 2500d, 0.50d)));
public int PrestigeRowBonusShards =>
    RunEarned < 2500d || board == null || Settings == null ? 0 : Math.Max(0, (board.Rows - Settings.startingRows) / 3);
public int PrestigeSkillBonusShards =>
    RunEarned < 2500d ? 0 : runSkillLevelsPurchased / 15;
public int PendingPrestigeShards {
    get {
        if (RunEarned < 2500d) return 0;
        int raw = BasePendingPrestigeShards + PrestigeRowBonusShards + PrestigeSkillBonusShards;
        return Math.Max(1, (int)Math.Ceiling(raw * PrestigeShardGainMultiplier - 1e-9d));
    }
}
public double PrestigeMultiplier =>
    (1d + TotalPrestigeShardsEarned * 0.35d) * (1d + PrestigeCount * 0.20d) * (PrestigeCount >= 5 ? 1.5d : 1d);
```

---

### `SaveSystem.cs`
- **Archivo y clase:** [`Assets/Scripts/Economy/SaveSystem.cs`](../Assets/Scripts/Economy/SaveSystem.cs) — `public sealed class SaveSystem : MonoBehaviour` (366 líneas). DTOs `[Serializable]` en el mismo archivo: `BallUpgradesSaveData`, `FloatEntrySaveData`, `IntEntrySaveData`, `PinSaveData`, `GameSaveData` (46 campos).
- **Responsabilidad:** Persistencia JSON en `Application.persistentDataPath/bouncybally_save.json` mediante guardado periódico (`30s`), debounce (`3s`), eventos de sistema (`OnApplicationPause`/`OnApplicationQuit`), y restauración ordenada de todos los módulos.
- **Variables y configuración clave:**
  - Constantes: `AutosaveInterval = 30f`, `DebounceInterval = 3f`.
  - Estáticos: `public static SaveSystem Instance { get; private set; }`, `SaveFilePath`, `HasSaveFile`.
  - Propiedades/Eventos: `public string LastSavedLabel { get; private set; } = "Not saved yet";`, `public event Action SaveStateChanged;`.
  - Estado interno: `game`, `board`, `spawner`, `tree`, `subscribedInventory`, `subscribedProgression`, `subscribedCollection`, `initialized`, `subscribed`, `isLoading`, `dirty`, `autosaveTimer`, `debounceTimer`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L137–145): Singleton (`Destroy(this)` si duplicado).
  - `Update()` (L182–192): Decrementa `autosaveTimer` y `debounceTimer` con `Time.unscaledDeltaTime`; dispara `SaveNow(true)` cuando expira cualquiera.
  - `OnApplicationPause(bool paused)` (L194–198): Guarda si `paused && initialized && !isLoading`.
  - `OnApplicationQuit()` (L200–204): Guarda al salir.
  - `OnDestroy()` (L361–365): Llama `Unsubscribe()` y limpia `Instance`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Initialize(GameManager gameManager, GaltonBoard galtonBoard, BallSpawner ballSpawner, SkillTreeController skillTree)` | Desuscribe previos, guarda referencias y suscribe `OnStateDirty` a 8 eventos (`game.ProgressChanged`, `game.MoneyChanged`, `Inventory.Changed`, `Progression.Changed`, `Collection.Changed`, `board.Changed`, `spawner.ConfigurationChanged`, `BallPlans.Changed`). | Registra 8 listeners de eventos. | Llamado por `GamePresentation.Start`. |
| `public bool SaveNow(bool isAutosave = false)` | Crea `GameSaveData`, recopila `ExportSaveState` de todos los sistemas, serializa con `JsonUtility.ToJson(data, true)`, escribe `.tmp`, borra previo y mueve `.tmp` a `SaveFilePath`. Actualiza `LastSavedLabel` y dispara `SaveStateChanged`. | E/S síncrona a disco y eventos UI. | Llamado por `Update`, `OnApplicationPause`, `OnApplicationQuit`, `GamePresentation.OnSaveGameClicked`. |
| `public bool TryLoad()` | Lee y deserializa `SaveFilePath`; activa `isLoading = true` en `try/finally` y restaura en orden estricto: `game` → `BallPlans` → `Inventory` → `board` → `tree` → `spawner` → `Progression` → `Collection`. Dispara `SaveStateChanged`. | Lectura de disco y restauración global del juego. | Llamado por `GamePresentation.Start`. |
| `public void DeleteSaveAndReset()` | Activa `isLoading = true`, borra `.json` y `.tmp`, ejecuta `game?.ResetFullSaveState()`, fija `LastSavedLabel = "New game"` y dispara `SaveStateChanged`. | Borra archivos en disco y resetea partida. | Llamado por `GamePresentation.OnResetSaveClicked`. |
| `private void OnStateDirty()` | Si `initialized && !isLoading`, marca `dirty = true` y reinicia `debounceTimer = DebounceInterval` (`3f`). | Programa autosave debounced. | Callback de 8 eventos de dominio. |
| `private void Unsubscribe()` | Remueve los 8 listeners (incluido `BallPlans.Changed`) y limpia referencias cacheadas. | Libera suscripciones. | Llamado por `Initialize`, `OnDestroy`. |

---

## Módulo 2: Board (`Assets/Scripts/Board/`)

### `GaltonBoard.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/GaltonBoard.cs`](../Assets/Scripts/Board/GaltonBoard.cs) — `[DefaultExecutionOrder(-100)] public class GaltonBoard : MonoBehaviour` (424 líneas).
- **Responsabilidad:** Instanciar y posicionar la pirámide de pines (`row + 1` por fila, hasta `MaxRows = 8`), adaptar la escala del tablero a la cámara ortográfica, gestionar `SlotView` y multiplicadores simétricos, diferir expansiones de fila entre tandas y ejecutar mejoras de pin individuales/en fila/masivas.
- **Variables y configuración clave:**
  - Constante: `public const int MaxRows = 8;`.
  - `[SerializeField]` (`Mayne.unity`): `rows` (`3`, sobrescrito por `Settings.startingRows`), `horizontalSpacing` (`1f`), `verticalSpacing` (`0.85f`), `topY` (`3f`), `centerOnCamera` (`true`), `pinPrefab` (`Assets/Prefab/Pin.prefab`), `slotViews` (`SlotView[9]`), `multipliers` (`{ 2, 1, 1, 2 }`), `colorPalette` (`Assets/GaltonColors.asset`).
  - Propiedades/Eventos: `Rows`, `RequestedRows`, `SlotUpgradeLevel`, `Colors`, `Effects` (lazy `GetComponent<GaltonEffects>()`), `CanExpand`, `public event Action Changed;`.
  - Estado interno: `pins` (`List<Pin[]>`), `initialRows`, `requestedRows`, `slotUpgradeLevel`, `spacingX`, `spacingY`, `layoutTop`, `layoutCenter`, `lastAspect`, `lastCameraSize`, `cachedEffects`, `cachedMainCamera`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L49–55): Carga `BouncyBallySettings.Current.startingRows`, fija `initialRows` y `requestedRows`.
  - `Start()` (L57–62): Ejecuta `UpdateLayout()`, `AddMissingRows()`, `RefreshSlots()`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void RequestExpansion()` | Si `CanExpand`, incrementa `requestedRows++` e invoca `Changed`. | Cola de expansión diferida. | Llamado por `GameManager.ApplySkill(BoardRows)`. |
| `public void ApplyPendingExpansion()` | Si cambió `aspect`/`orthographicSize` o `rows != requestedRows`: actualiza `rows = requestedRows`, recalcula `UpdateLayout()`, añade pines faltantes, reposiciona pines existentes, refresca slots e invoca `Changed`. | Instancia nuevos `Pin`, mueve transformadas, refresca slots. | Llamado por `BallSpawner` cuando `pendingBalls == 0`. |
| `private void AddMissingRows()` | Mientras `pins.Count < rows`, instancia `row + 1` `pinPrefab` como hijos en `GetPinPosition`, llama `BindBoard` y `SetColorPalette`. | `Instantiate` de `Pin`. | Llamado por `Start`, `ApplyPendingExpansion`, `ResetRun`, `ImportSaveState`. |
| `private void UpdateLayout()` | Calcula escala `fit` según tamaño ortográfico de `MainCamera` y `boardWidth`/`boardHeight`, ajusta `spacingX/Y`, `layoutCenter` y `layoutTop`. | Modifica estado de layout interno. | Llamado por `Start`, `ApplyPendingExpansion`, `ResetRun`, `ImportSaveState`. |
| `public void ResetRun()` | Destruye todos los `Pin`, restaura `rows = initialRows`, `requestedRows = rows`, `slotUpgradeLevel = 0`, reconstruye layout/pines/slots e invoca `Changed`. | `Destroy` + `Instantiate` masivo. | Llamado por `GameManager.TryPrestige` y `ResetFullSaveState`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta `boardRows = rows`, `slotUpgradeLevel` y lista de `PinSaveData` (fila, col, nivel, tuning y `modifierId`). | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data, PinModuleInventory inventory, BouncyBallySettings settings)` | Libera inventario, destruye pines, restaura `rows` y `slotUpgradeLevel`, reconstruye tablero y restaura cada pin + `inventory.RestoreEquip`. Invoca `Changed`. | Reconstrucción completa del tablero y equipamiento. | Llamado por `SaveSystem.TryLoad`. |
| `public void EndBatch(int id)` | Llama `pin.ForgetBatch(id)` en cada pin del tablero. | Limpia contadores por tanda. | Llamado por `BallSpawner.BallFinished`. |
| `public Pin GetPin(int row, int column)` | Retorna `pins[row][column]` (sin validación de rango). | Ninguno. | Llamado por `BallController`, `ImportSaveState`. |
| `public IReadOnlyList<Pin> GetRow(int row)` | Retorna `pins[row]` (sin validación de rango). | Ninguno. | Llamado por `Pin.GetEffectiveRightChance`, `ProgressionSystem`. |
| `public int GetPinRow(Pin target)` | Búsqueda lineal del índice de fila donde se encuentra `target` (o `-1`). | Ninguno. | Llamado por `Pin.OnPointerClick`, `PinWorkshopUI`. |
| `public Pin GetCheapestUpgradablePin()` | Encuentra el pin con `BonusPerLevel > 0` de menor `UpgradeCost` finito (desempate a menor `Level`). | Ninguno. | Llamado por `TryUpgradeSmart`, `PinWorkshopUI`. |
| `public int GetCheapestUpgradableRow()` | Devuelve el índice de fila con menor `GetRowCost(r)` finito. | Ninguno. | Llamado por `PinWorkshopUI`. |
| `public int TryUpgradeSmart(int maxPurchases = 1)` | Hasta `maxPurchases` veces, busca el pin más barato, gasta dinero (`TrySpendMoney`), llama `IncreaseLevel()` y `PlayImpact()`. Emite `Changed` si compró >=1. | Múltiples `MoneyChanged` y un `Changed`. | Llamado por `TryUpgradeMaxAffordable`, `PinWorkshopUI`. |
| `public int TryUpgradeMaxAffordable(int safetyCap = 200)` | Delega en `TryUpgradeSmart(safetyCap)`. | Ídem. | Llamado por `Pin.OnPointerClick`, `PinWorkshopUI`. |
| `internal void NotifyPinUpgrade()` | Invoca `Changed?.Invoke()`. | Notifica UI y `SaveSystem`. | Llamado por `Pin`. |
| `public double GetRowCost(int row)` | Suma `pin.UpgradeCost` de toda la fila (`+Inf` si fuera de rango). | Ninguno. | Llamado por `GetCheapestUpgradableRow`, `CanUpgradeRow`, `TryUpgradeRow`, `PinWorkshopUI`. |
| `public bool CanUpgradeRow(int row)` | Comprueba fila válida, `WorkshopUnlocked`, `BonusPerLevel > 0` en todos los pines y `Money >= cost`. | Ninguno. | Llamado por `TryUpgradeRow`, `PinWorkshopUI`. |
| `public bool TryUpgradeRow(int row)` | Valida `CanUpgradeRow` y `TrySpendMoney(cost)`; sube nivel e impacta cada pin de la fila e invoca `Changed`. | Gasta dinero y actualiza toda una fila. | Llamado por `Pin.OnPointerClick`, `PinWorkshopUI`. |
| `public void UpgradeSlots()` | Incrementa `slotUpgradeLevel++`, llama `RefreshSlots()` e invoca `Changed`. | Duplica multiplicadores de slots. | Llamado por `GameManager.ApplySkill(SlotMultiplier)`. |
| `private void RefreshSlots()` | Activa/desactiva `slotViews[0..rows]`, posiciona con `GetSlotPosition` y configura tamaño/color vía `SlotView.Setup`. | Actualiza escena y sprites de slots. | Llamado por `Start`, `ApplyPendingExpansion`, `ResetRun`, `ImportSaveState`, `UpgradeSlots`. |
| `public void NotifySlotLand(int column)` | Llama `slotViews[column].PlayLand(isEdge)` si el índice y la vista están activos. | Dispara animación de impacto del slot. | Llamado por `BallSpawner.RecordResult`. |
| `public Vector3 GetPinPosition(int row, int column)` | `layoutCenter + ((column - row * 0.5f) * spacingX, layoutTop - row * spacingY, 0)`. | Ninguno. | Llamado por `AddMissingRows`, `ApplyPendingExpansion`, `GetSpawnPosition`. |
| `public Vector3 GetSlotPosition(int column)` | `layoutCenter + ((column - rows * 0.5f) * spacingX, layoutTop - rows * spacingY, 0)`. | Ninguno. | Llamado por `RefreshSlots`, `BallController`. |
| `public Vector3 GetSpawnPosition(float margin = 1f)` | Proyecta el pin `(0,0)` a viewport, fuerza `y = 1f` (borde superior visible) y reconvierte a mundo `+ up * margin`. | Ninguno. | Llamado por `BallSpawner`, `SkillTreeController`, `GamePresentation`, `ProgressionUI`, `GamblingPanel`. |
| `public double GetMultiplier(int column)` | `BaseSlotMultiplier(column) * Math.Pow(2d, slotUpgradeLevel)` (`1d` si fuera de rango). | Ninguno. | Llamado por `RefreshSlots`, `BallController`, `DistributionChart`. |
| `private double BaseSlotMultiplier(int column)` | Calcula el multiplicador simétrico escalado exponencialmente respecto a `initialRows` (ver lógica crítica). | Ninguno. | Interno. |

- **Lógica crítica (`GaltonBoard.cs`, L409–423 — Multiplicador simétrico de slots):**
```csharp
private double BaseSlotMultiplier(int column)
{
    int distanceFromEdge = Math.Min(column, rows - column);
    if (multipliers == null || multipliers.Length == 0) return Math.Pow(2d, distanceFromEdge);
    if (rows == initialRows && column < multipliers.Length) return Math.Max(1, multipliers[column]);

    double outerValue = Math.Max(1, multipliers[0]);
    double rowGrowth = Math.Pow(2d, Math.Max(0, rows - initialRows));
    double step = Math.Pow(2d, distanceFromEdge);
    int center = multipliers.Length / 2;
    bool edgesAreStronger = multipliers[0] >= multipliers[center];
    if (edgesAreStronger)
        return Math.Max(1d, outerValue * rowGrowth / step);
    return outerValue * rowGrowth * step;
}
```

---

### `Pin.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/Pin.cs`](../Assets/Scripts/Board/Pin.cs) — `public class Pin : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler` (449 líneas).
- **Responsabilidad:** Representar un pin del tablero: probabilidad direccional y sesgo (`PinTuning`), nivel y bono multiplicador, módulo equipado (`PinModifierDefinition`) con 16 efectos distintos, conteo de visitas por `batchId`, animaciones de impacto/reposo y atajos de ratón/teclado en tablero.
- **Variables y configuración clave:**
  - `[SerializeField]` (`Assets/Prefab/Pin.prefab`): `rightChance` (`0.5f`), `multiplierBonus` (`0f`), `bonusPerLevel` (`0.1f`), `initialUpgradeCost` (`10f` en C#, `20` en prefab), `upgradeCostMultiplier` (`1.6f` en C#, `1.8` en prefab), `level` (`0`), `impactDuration` (`0.16f`), `impactGrow` (`0.18f`), `hoverBrightness` (`0.3f`), `tuningStep` (`0`), `tuningPurchases` (`0`), `modifierSymbol` (`TMP_Text` hijo `"ModifierSymbol"`).
  - Propiedades: `Modifier`, `CachedRenderer`, `Board`, `TuningStep`, `TuningPurchases`, `RightChance`, `LeftChance`, `Level`, `BonusPerLevel`, `MultiplierBonus`, `DisplayMultiplier`, `CurrentColor`, `UpgradeCost`, `CanUpgrade`.
  - Estado interno: `hovered`, `selectedInWorkshop`, `placementClickSequence`, `board`, `spriteRenderer`, `colorPalette`, `impactTimer`, `restingScale`, `batchHits` (`Dictionary<int, int>`).
- **Ciclo de vida de Unity e EventSystem:**
  - `Awake()` (L247–256): Normaliza tuning, aplica `Settings.pinScale`, asigna sprite `GaltonTheme.Disc`, refresca color y símbolo.
  - `Update()` (L263–306): Early-out si `impactTimer <= 0 && Modifier == null`. Anima pulso elástico de impacto, flash blanco, respiración ambiental cuando lleva módulo (`!ReducedMotion`) y flotación del texto `modifierSymbol`.
  - `OnDisable()` (L308–315): Restaura escalas y colores base.
  - `OnPointerClick(PointerEventData)` (L343–373): Selecciona/coloca módulo vía `GamePresentation.Instance.SelectPin(this)` (evitando disparo accidental en multi-clic de colocación con `placementClickSequence`), o ejecuta Ctrl+Click (max affordable), Shift+Click (toda la fila) o doble clic (subir 1 nivel).
  - `OnPointerEnter` / `OnPointerExit` (L397–407): Cambia estado `hovered` y refresca brillo.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void SetSelected(bool value)` | Actualiza `selectedInWorkshop` y llama `RefreshColor()`. | Cambia tintado visual. | Llamado por `PinWorkshopUI.Select` y `Close`. |
| `public double TuningCost(int direction)` | Valida desplazamiento dentro de `[0.3, 0.7]` y consulta `PinTuning.Cost(...)` (`+Inf` si fuera de límites). | Ninguno. | Llamado por `CanTune`, `TryTune`, `PinWorkshopUI`. |
| `public bool CanTune(int direction)` | Verifica `PinTweakerUnlocked`, `direction ∈ {-1, 1}`, dentro de rango y `Money >= TuningCost(direction)`. | Ninguno. | Llamado por `TryTune`, `PinWorkshopUI`. |
| `public bool TryTune(int direction)` | Valida `CanTune` y gasta dinero; ajusta `tuningStep`, incrementa `tuningPurchases`, notifica tablero, reproduce impacto y SFX. | Gasta dinero, cambia `RightChance`, guarda dirty. | Llamado por `PinWorkshopUI.Tune`. |
| `public void SetModifier(PinModifierDefinition modifier)` | Asigna `Modifier`, limpia `batchHits`, refresca color/símbolo, dispara impacto y `board?.NotifyPinUpgrade()`. | Cambia visual y sinergia del pin. | Llamado por `PinModuleInventory`. |
| `public void ForgetBatch(int batch)` | Elimina `batch` de `batchHits`. | Libera entrada de diccionario. | Llamado por `GaltonBoard.EndBatch`. |
| `public float GetEffectiveRightChance(int row, int index)` | Retorna `RightChance`, salvo si `Modifier.effect == Magnet`: empuja `pull = Clamp(0.18f * powerFactor, 0.1f, 0.42f)` desde el centro de la fila hacia el borde más cercano (limitado a `[0.05f, 0.95f]`). | Ninguno. | Llamado por `BallController.Traverse`. |
| `public bool RollModifierChance(float chanceMultiplier = 1f, BallDefinition ball = null)` | Calcula `base + GetModuleChanceBonus`, potencia vía `GameManager.BoostChance` y multiplica por `chanceMultiplier` antes de tirar `Random.value`. | Ninguno. | Llamado por `ResolveContactBonus`, `BallController.Traverse`. |
| `public double ResolveContactBonus(double bonus, int batch, int alternating, int chain, float chanceMultiplier = 1f, int row = 0, BallDefinition ball = null)` | Registra uso en `Progression.NotifyModuleUse`, incrementa `batchHits[batch]`, calcula `amount` con `biasSynergy` y `powerFactor`, y aplica el `switch` de los 16 `PinModifierEffect` (ver lógica crítica). | Puede disparar `PlayImpact()` (`Nova`) e incrementa `batchHits`. | Llamado por `BallController.Traverse`. |
| `public void BindBoard(GaltonBoard owner)` | Asigna referencia `board`. | Ninguno. | Llamado por `GaltonBoard.AddMissingRows`. |
| `public bool TryUpgrade()` | Valida `CanUpgrade` y `TrySpendMoney(UpgradeCost)`; incrementa nivel, impacta, reproduce SFX y notifica tablero. | Gasta dinero y sube nivel. | Llamado por `OnPointerClick`, `PinWorkshopUI`. |
| `private void NormalizeTuning()` | Convierte cualquier `rightChance != 0.5f` heredado del inspector en `tuningStep`, fija `rightChance = 0.5f` y alinea `tuningPurchases`. | Normaliza estado serializado. | Llamado por `Awake`, `RestoreState`. |
| `public void PlayImpact()` | Activa `impactTimer = Max(0.01f, impactDuration)`. | Inicia animación de pulso en `Update`. | Llamado por `BallController`, `Pin`, `GaltonBoard`. |
| `public void SetColorPalette(GaltonColors palette)` | Asigna `colorPalette` y llama `RefreshColor()`. | Actualiza color. | Llamado por `GaltonBoard.AddMissingRows`. |
| `internal void IncreaseLevel()` | Incrementa `level++` y llama `RefreshColor()`. | Sube nivel y actualiza color. | Llamado por `TryUpgrade`, `GaltonBoard`. |
| `public void RestoreState(int newLevel, int newTuningStep, int newTuningPurchases)` | Restaura y acota nivel/tuning, llama `NormalizeTuning`, `RefreshColor` y `RefreshModifierSymbol`. | Reconstruye estado guardado. | Llamado por `GaltonBoard.ImportSaveState`. |
| `private static bool IsShiftHeld()` | Consulta teclas Shift (Input System o Legacy). | Ninguno. | Llamado por `OnPointerClick`. |
| `private static bool IsCtrlHeld()` | Consulta teclas Ctrl (Input System o Legacy). | Ninguno. | Llamado por `OnPointerClick`. |
| `private void RefreshColor()` | Mezcla `CurrentColor` con blanco (`0.65` selección, `hoverBrightness` hover) y llama `RefreshModifierSymbol()`. | Actualiza `spriteRenderer.color` y TMP. | Llamado en cambios de estado/hover/impacto. |
| `private void RefreshModifierSymbol()` | Activa o desactiva `modifierSymbol`, configura texto/auto-size/color de contraste/outline (`0.22f`) y `sortingOrder = 10` (`GetComponent<Renderer>()`). | Actualiza/muta TMP Renderer. | Llamado por `Awake`, `SetModifier`, `RestoreState`, `RefreshColor`. |

- **Lógica crítica (`Pin.cs`, L150–196 — Sinergia por sesgo y los 16 módulos de pin):**
```csharp
int hits = batchHits.TryGetValue(batch, out int previous) ? previous + 1 : 1;
batchHits[batch] = hits;
double powerFactor = game != null && game.Inventory != null ? game.Inventory.GetModulePowerFactor(Modifier) : 1d;
double amount = Modifier.amount * (1d + Mathf.Abs(RightChance - 0.5f) * 2f * Modifier.biasSynergy) * powerFactor;
// Efectos destacados:
// Echo: bonus * max(1, amount) | Streak: +amount cada hitThreshold golpes | Capacitor: +amount * hits
// Nova: +amount cada hitThreshold (si no, +amount*0.25) | Gravity: +amount * (1.2 + row * 0.25)
// Vortex: +amount * (1 + 0.35 * (EquippedCount - 1)) | Jackpot: si acierta Roll -> (bonus + amount*4)*3
```

---

### `PinModuleInventory.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/PinModuleInventory.cs`](../Assets/Scripts/Board/PinModuleInventory.cs) — `public class PinModuleInventory : MonoBehaviour` (168 líneas).
- **Responsabilidad:** Inventario de módulos únicos (`PinModifierDefinition`), asignación 1-a-1 a pines en escena, nivel de mejora de cada módulo mediante `BallPlans`, y persistencia/reseteo.
- **Variables y configuración clave:**
  - Privados: `owned` (`List<PinModifierDefinition>`), `equipped` (`Dictionary<Pin, PinModifierDefinition>`), `moduleLevels` (`Dictionary<string, int>`, `Ordinal`).
  - Propiedades/Eventos: `OwnedModules` (`IReadOnlyList<PinModifierDefinition>`), `EquippedCount => equipped.Count`, `public event Action Changed;`.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool Owns(PinModifierDefinition modifier)` | Verifica `modifier != null`, `id` no vacío y presencia en `owned` por `id`. | Ninguno. | Llamado por `CanUpgradeModule`, `RestoreEquip`, `PinWorkshopUI`. |
| `public int GetModuleUpgradeLevel(PinModifierDefinition modifier)` | Busca nivel en `moduleLevels[modifier.id]` (`0` por defecto). | Ninguno. | Llamado por `GetUpgradePlanCost`, `GetModulePowerFactor`, `GetModuleChanceBonus`, `PinWorkshopUI`. |
| `public int GetUpgradePlanCost(PinModifierDefinition modifier)` | Retorna `1 + level` (`int.MaxValue` si inválido o overflow). | Ninguno. | Llamado por `CanUpgradeModule`, `TryUpgradeModule`, `PinWorkshopUI`. |
| `public bool CanUpgradeModule(PinModifierDefinition modifier)` | Comprueba `Owns`, `WorkshopUnlocked`, costo válido y `BallPlans.Count >= cost`. | Ninguno. | Llamado por `TryUpgradeModule`, `PinWorkshopUI`. |
| `public bool TryUpgradeModule(PinModifierDefinition modifier)` | Gasta `BallPlans.TrySpend(cost)`, incrementa `moduleLevels[id]` e invoca `Changed`. | Gasta planos y sube nivel del módulo. | Llamado por `PinWorkshopUI.UpgradeSelectedModule`. |
| `public double GetModulePowerFactor(PinModifierDefinition modifier)` | `1d + GetModuleUpgradeLevel(modifier) * 0.25d`. | Ninguno. | Llamado por `Pin`, `BallController`, `PinWorkshopUI`. |
| `public float GetModuleChanceBonus(PinModifierDefinition modifier)` | `GetModuleUpgradeLevel(modifier) * 0.03f`. | Ninguno. | Llamado por `Pin.RollModifierChance`. |
| `public bool Grant(PinModifierDefinition modifier)` | Añade a `owned` si no estaba presente por `id` e invoca `Changed`. | Desbloquea módulo único. | Llamado por `GameManager.ApplyCollectionReward`. |
| `public int Available(PinModifierDefinition modifier)` | Devuelve `1` si está en `owned` (por referencia) y no está en `equipped.Values`; si no `0`. | Ninguno. | Llamado por `Equip`, `PinWorkshopUI`. |
| `public bool Equip(Pin pin, PinModifierDefinition modifier)` | Valida `WorkshopUnlocked`, `pin != null` y disponibilidad (`modifier == null || Available > 0`), actualiza `equipped`, llama `pin.SetModifier` e invoca `Changed`. | Equipa/desequipa pin. | Llamado por `PinWorkshopUI.Select`. |
| `public void ReleaseAll()` | Llama `SetModifier(null)` en cada pin en `equipped`, limpia el diccionario e invoca `Changed`. | Desequipa todos los pines. | Llamado por `GameManager.TryPrestige`, `GaltonBoard.ImportSaveState`, `ImportSaveState`, `ResetAll`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta IDs de `owned` y niveles `> 0` de `moduleLevels`. | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data, BouncyBallySettings settings)` | Llama `ReleaseAll()`, limpia listas, resuelve `owned` contra `settings.modifiers`, restaura niveles e invoca `Changed`. | Restaura inventario guardado. | Llamado por `SaveSystem.TryLoad`. |
| `public void RestoreEquip(Pin pin, PinModifierDefinition mod)` | Si otro pin tenía `mod`, lo desequipa; asigna `equipped[pin] = mod`, llama `pin.SetModifier(mod)` e invoca `Changed`. | Restaura módulo equipado en pin. | Llamado por `GaltonBoard.ImportSaveState`. |
| `public void ResetAll()` | Llama `ReleaseAll()`, limpia `owned` y `moduleLevels` e invoca `Changed`. | Borra todo el inventario. | Llamado por `GameManager.ResetFullSaveState`. |

---

### `PinTuning.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/PinTuning.cs`](../Assets/Scripts/Board/PinTuning.cs) — `public static class PinTuning` (C# puro, 21 líneas).
- **Responsabilidad:** Límites simétricos y cálculo de coste super-exponencial (`first * exponent^(purchases^2)`) para los ajustes de probabilidad de desvío en pines.
- **Constantes:** `MaxSteps = 4`, `StepSize = 0.05f`, `MinimumChance = 0.3f`, `MaximumChance = 0.7f`.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static double Cost(int purchases, int direction, double first = 50000d, double exponent = 1.1d)` | Valida parámetros, verifica en espacio logarítmico que no desborde `double.MaxValue` (`Log(first) + purchases^2 * Log(exponent) <= Log(MaxValue) - 1`), calcula `Ceiling(Round(..., 6))` si `< 1e12`. | Ninguno. | Llamado por `Pin.TuningCost` (constantes usadas también por `Pin`). |

---

### `SlotView.cs`
- **Archivo y clase:** [`Assets/Scripts/Board/SlotView.cs`](../Assets/Scripts/Board/SlotView.cs) — `public class SlotView : MonoBehaviour` (93 líneas).
- **Responsabilidad:** Mostrar el multiplicador y placa coloreada de cada slot inferior y reproducir una animación elástica tipo trampolín con flash blanco al recibir bolas.
- **Variables y configuración clave:** `[SerializeField] private TMP_Text multiplierText;` (cableado en 9 hijos `Slot 1..9` de `GaltonBoard` en `Mayne.unity`), `plate` (`SpriteRenderer`), `basePlateColor`, `restingLocalPos`, `restingLocalScale`, `scaleCaptured`, `landTimer`, `landDuration`, `landIsEdge`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L18–23): Cachea `SpriteRenderer` (`plate`), captura `restingLocalScale` y marca `scaleCaptured = true`.
  - `Update()` (L64–92): Si `landTimer > 0`, anima escala elástica (`sin(t*2.2π)*(1-t)^2`), hundimiento Y y flash blanco (omitidos los movimientos si `GaltonEffects.ReducedMotion`); al finalizar restaura posición, escala y color base.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Setup(double multiplier, GaltonColors colors, float width, float height)` | Captura escala si estaba inactivo al iniciar, cancela rebote activo, ajusta rectángulo de texto al 92%×85%, formatea `"x" + GaltonNumbers.Format`, calcula color de placa y contraste WCGA (`GaltonTheme.TextColorFor`), asigna `plate.size` y `plate.color`. | Modifica transformada, TMP y `SpriteRenderer`. | Llamado por `GaltonBoard.RefreshSlots`. |
| `public void PlayLand(bool isEdge)` | Si `activeInHierarchy`, inicia `landTimer` (`0.30f` en bordes, `0.24f` interior). | Activa animación en `Update`. | Llamado por `GaltonBoard.NotifySlotLand`. |

---

## Módulo 3: Balls Core (`Assets/Scripts/Balls/`)

### `BallBase.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallBase.cs`](../Assets/Scripts/Balls/BallBase.cs) — `[RequireComponent(typeof(SpriteRenderer))] public class BallBase : MonoBehaviour` (213 líneas).
- **Responsabilidad:** Mantener estado económico y visual de cada bola instanciada, acumular bonos de pin, calcular recompensa base, gestionar duplicados, animar el squash-and-stretch/pop de aparición y delegar hooks en `BallBehaviour`.
- **Variables y configuración clave:**
  - `[SerializeField]`: `baseValue` (`1d`), `multiplierBonus` (`0d`).
  - Registro estático: `internal static readonly List<BallBase> ActiveBalls` (capacidad 64, usado por `ChemicalBallBehaviour`).
  - Propiedades/Eventos: `CachedRenderer`, `Behavior` (`BallBehaviour`), `SpeedMultiplier` (`1f`), `event Action<Color, Color, double> VisualChanged`, `BaseValue`, `MultiplierBonus`, `VisualValue`, `IsDuplicate`, `HasTouchedPin`, `HasDuplicated`, `Definition`, `Appearance`, `GainFactor`.
  - Estado interno: `colors`, `ballRenderer`, `identityColor`, `gainFactor`, `alpha`, `restingScale`, `pendingScaleCapture`, `spawnAnimTimer`, `spawnAnimDuration`, `spawnAnimIsDup`, `contactCounter`.
- **Ciclo de vida de Unity:**
  - `OnEnable()` / `OnDisable()` / `OnDestroy()` (L104–118): Registran y eliminan la instancia de `ActiveBalls`.
  - `Update()` (L120–154): Captura `restingScale` diferida (`pendingScaleCapture`) tras el escalado en `BallController.Setup`; ejecuta animación de aparición (`0.16s` squash-and-stretch normal o `0.18s` pop de duplicado, omitida bajo `ReducedMotion`).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void MarkPinTouched()` | Marca `HasTouchedPin = true`. | Mutación de bandera. | Llamado por `BallSpawner`. |
| `public void MarkDuplicated()` | Marca `HasDuplicated = true`. | Evita re-duplicación (salvo Ghost). | Llamado por `BallSpawner`. |
| `public void SetDefinitions(BallDefinition definition, BallDefinition appearance)` | Guarda tipo original y apariencia efectiva (`appearance ?? definition`). | Asigna metadatos de tipo. | Llamado por `BallSpawner`. |
| `public void SetIdentityColor(Color color)` | Almacena `identityColor`. | Ninguno hasta `UpdateVisualValue`. | Llamado por `BallController.Setup`. |
| `public void Configure(BallBehaviour behavior)` | Asigna estrategia `Behavior`. | Ninguno. | Llamado por `BallController.Setup`. |
| `public virtual void Setup(double value, GaltonColors palette)` | Reinicia estadísticas y flags, prepara animación de spawn (`pendingScaleCapture = true`), llama `UpdateVisualValue(baseValue)` y `Behavior?.OnSetup(this)`. | Inicia animación y emite `VisualChanged`. | Llamado por `BallController.Setup`. |
| `public void SetupDuplicate(double inheritedMultiplierBonus, float duplicateGainFactor, float duplicateAlpha)` | Marca `IsDuplicate = true`, hereda `multiplierBonus`, ajusta `gainFactor` y `alpha`, lanza animación pop (`0.18s`) y llama `UpdateVisualValue`. | Ajusta transparencia y dispara `VisualChanged`. | Llamado por `BallSpawner.SpawnDuplicate`. |
| `public int RollContacts()` | Delega en `Behavior?.RollContacts(this) ?? 1`. | Ninguno (o RNG en Sticky). | Llamado por `BallController.Traverse`. |
| `public bool Direction(int row, bool right)` | Delega en `Behavior?.OverrideDirection(row, right) ?? right`. | Ninguno. | Llamado por `BallController.Traverse`. |
| `public void Contact(Pin pin)` | Incrementa `contactCounter++` y llama `Behavior?.OnPinContact(this, pin, contactCounter)`. | Puede buffear bolas vecinas (`Chemical`). | Llamado por `BallController.Traverse`. |
| `public IEnumerator Resolve(BallController controller, Action<double> done)` | Corrutina: delega en `Behavior.ResolveLanding(...)` o invoca `done?.Invoke(1d)`. | Puede abrir ruleta o dar planos. | Llamado por `BallController.Traverse`. |
| `public virtual double AddPinBonus(double amount)` | Pasa `amount` por `Behavior.ModifyPinBonus`, escala por `gainFactor`, suma a `multiplierBonus` y llama `UpdateVisualValue`. | Actualiza valor visual y `VisualChanged`. | Llamado por `BallController`, `ChemicalBallBehaviour`. |
| `public virtual double ComputeReward(double slotMultiplier)` | `baseValue * (1 + multiplierBonus) * Max(1, slotMultiplier)`, pasa por `Behavior.ModifyReward` y llama `UpdateVisualValue`. | Actualiza `VisualValue` y `VisualChanged`. | Llamado por `BallController.Traverse`. |
| `public void UpdateVisualValue(double value)` | Calcula tintado mezclando `identityColor` con `colors.ForBall`/`ForTrail` (`0.25`/`0.30`) y `alpha`, actualiza `ballRenderer.color` e invoca `VisualChanged`. | Actualiza `SpriteRenderer` y `BallVisualEffects`. | Llamado por `Setup`, `SetupDuplicate`, `AddPinBonus`, `ComputeReward`. |

---

### `BallBatchState.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallBatchState.cs`](../Assets/Scripts/Balls/BallBatchState.cs) — `public enum BallBatchPhase { Ready, Dropping, CoolingDown }` + `public sealed class BallBatchState` (C# puro, 69 líneas).
- **Responsabilidad:** Máquina de estados finita por ranura de tanda (`0..4`) que controla disponibilidad, bolas pendientes de caída y tiempo restante de enfriamiento (con recarga simultánea opcional).
- **Variables y configuración clave:** Propiedades `Phase`, `Remaining`, `Total`, `Cooldown`, `RemainingCooldown`, `Progress` (`1` en `Ready`, `0` en `Dropping` si no hay recarga en vuelo, o ratio normalizado); campo privado `concurrentRecharge`.
- **Ciclo de vida de Unity:** Ninguno (lógica pura C#).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool TryBegin(int count, float cooldown, bool rechargeInFlight = false)` | Rechaza si `Phase != Ready`, `count ∉ [1, 500]`, `cooldown < 0.25f` o no finito; entra en `Dropping` e inicializa contadores. | Cambia fase a `Dropping`. | Llamado por `BallSpawner.TryLaunch` / `TryLaunchAutoBatch`. |
| `public bool CompleteBall()` | Decrementa `Remaining`; al llegar a `0`, asigna `Cooldown` (si no hubo recarga en vuelo) y pasa a `CoolingDown` o `Ready`. | Transiciona estado de la tanda. | Llamado por `BallSpawner.BallFinished`. |
| `public bool AddExtraBall()` | Si `Phase == Dropping && Remaining > 0`, incrementa `Remaining++` y `Total++`. | Amplía tanda por duplicación. | Llamado por `BallSpawner.SpawnDuplicate`. |
| `public void Advance(float seconds, float rateMultiplier = 1f)` | Reduce `RemainingCooldown` por `seconds * rateMultiplier` durante `CoolingDown` o `Dropping` con `concurrentRecharge`; pasa a `Ready` al llegar a `0`. | Avanza temporizador de recarga. | Llamado por `BallSpawner.Update`. |

---

### `BallBehaviour.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallBehaviour.cs`](../Assets/Scripts/Balls/BallBehaviour.cs) — `public abstract class BallBehaviour : ScriptableObject` (36 líneas).
- **Responsabilidad:** Clase base polimórfica (Strategy) para definir parámetros físicos/económicos y ganchos de comportamiento y VFX de cada variante de bola.
- **Variables y configuración clave (públicas en Inspector):** `speedFactor` (`1f`), `sizeFactor` (`1f`), `bounceFactor` (`1f`), `flatPinBonus` (`0d`), `pinBonusFactor` (`1d`), `rewardFactor` (`1d`), `randomOnly` (`false`), `appearanceChance` (`0f`); propiedades virtuales `TraitTag` (`""`), `HasCustomSpark` (`false`), `HasHeavyLanding` (`speedFactor <= 0.35f`).
- **Ciclo de vida de Unity:** Ninguno (`ScriptableObject`).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public virtual void OnSetup(BallBase ball)` | Gancho vacío tras inicializar `BallBase`. | Sobrescrito por `Constructor`, `Marble`. | Llamado por `BallBase.Setup`. |
| `public virtual bool OverrideDirection(int row, bool defaultRight)` | Retorna `defaultRight`. | Sobrescrito por `Trick`. | Llamado por `BallBase.Direction`. |
| `public virtual int RollContacts(BallBase ball)` | Retorna `1`. | Sobrescrito por `Sticky`. | Llamado por `BallBase.RollContacts`. |
| `public virtual double ModifyPinBonus(double amount, BallBase ball)` | `amount * pinBonusFactor + flatPinBonus`. | Ninguno. | Llamado por `BallBase.AddPinBonus`. |
| `public virtual double ModifyReward(double baseReward, BallBase ball)` | `baseReward * rewardFactor`. | Ninguno. | Llamado por `BallBase.ComputeReward`. |
| `public virtual void OnPinContact(BallBase ball, Pin pin, int contactCount)` | Gancho vacío en cada contacto. | Sobrescrito por `Chemical`. | Llamado por `BallBase.Contact`. |
| `public virtual void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` | Gancho vacío para partículas de pin. | Sobrescrito por todas salvo ninguna (las 11 lo implementan). | Llamado por `GaltonEffects.PlayBallPinSignature`. |
| `public virtual void PlayLandingEffect(GaltonEffects fx, Vector3 position, Color color, double reward)` | Gancho vacío en aterrizaje. | Sobrescrito por `Constructor`. | Llamado por `GaltonEffects.PlaySlot`. |
| `public virtual IEnumerator ResolveLanding(BallBase ball, BallController controller, Action<double> done)` | Corrutina por defecto: `done?.Invoke(1d); yield break;`. | Sobrescrito por `Constructor`, `Gambler`, `Marble`. | Llamado por `BallBase.Resolve`. |

---

### `BallController.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallController.cs`](../Assets/Scripts/Balls/BallController.cs) — `[RequireComponent(typeof(BallBase))] public class BallController : MonoBehaviour` (309 líneas).
- **Responsabilidad:** Controlar la corrutina completa de recorrido cinemático de una bola desde su aparición sobre cámara hasta el slot, resolviendo dirección, modificadores, rebotes múltiples, duplicación en Mirror/Dupliball, pago final, SFX y VFX.
- **Variables y configuración clave:**
  - `[SerializeField]` (en `Ball.prefab`): `segmentDuration` (`0.3f` en C#, `0.2` en prefab, sobrescrito por `Settings`), `bounceHeight` (`0.55f` en C#, `1.5` en prefab, escalado por `bounceFactor`), `pinContactOffset` (`0.25` en prefab; campo heredado no usado o reemplazado por bounds).
  - Estáticos: `EndDelay = new WaitForSeconds(0.15f)`, `internal static readonly List<BallController> ActiveControllers` (`64`).
  - Propiedades: `IsFirstArrival`, `BatchSlot`, `BatchId`, `CloneDepth`, `Type`, `Stats`, `BaseSpeed`, `PinBonus`, `SlotBonus`, `PayoutFactor`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L52–57): Cachea `ball` (`BallBase`), `visuals` (`BallVisualEffects`), `ballRenderer` (`SpriteRenderer`).
  - `OnEnable()` / `OnDisable()` (L59–68): Registra/elimina en `ActiveControllers`.
  - `OnDestroy()` (L227–231): Remueve de `ActiveControllers` y llama `Finish()` como seguro ante destrucciones externas.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Setup(GaltonBoard targetBoard, BallSpawner owner, double value, float movementSpeed, double extraPinBonus, double extraSlotBonus, BallDefinition definition, double payoutFactor, int id = 0, int slot = 0, int row = 0, int column = 0, bool forceFirstDirection = false, bool forcedRightDirection = false, int depth = 0)` | Inicializa parámetros de instancia y duplicado, aplica `Settings.segmentDuration`/`ballScale`/`payoutMultiplier`, configura `BallBase`, multiplica `speed`/`localScale`/`bounceHeight` por `Behavior` e inicia `StartCoroutine(Traverse())`. | Arranca corrutina de recorrido. | Llamado por `BallSpawner.SpawnBallInstance` y `SpawnDuplicate`. |
| `private IEnumerator Traverse()` | Cae al pin `(0,0)` (o parte desde `startRow`/`startColumn` si es duplicado); en cada fila resuelve dirección, alternancias, cadena, modificadores de velocidad (`Accelerator`/`Gravity`), contactos múltiples (`Sticky` + `BouncyRage`), bonos de pin, `Pulse`, `Mirror`, `NotifyPinHit` y salto Bézier; al final calcula y entrega el pago tras `ball.Resolve` y destruye el objeto. | Suma dinero, reproduce audio/VFX, puede crear clones o abrir ruleta, llama `Destroy(gameObject)`. | Iniciado por `Setup`. |
| `internal void CancelForReset()` | Marca `finished = true`, detiene corrutinas y destruye `gameObject`. | Aborta bola sin completar pago ni descontar `BallBatchState`. | Llamado por `BallSpawner.CancelAllActiveBalls`. |
| `private void Finish()` | Si no había terminado, marca `finished = true` y llama `spawner.BallFinished(batchId)`. | Libera ranura en `BallSpawner`. | Llamado por `Traverse`, `OnDestroy`. |
| `private Vector3 PinContact(int row, int column)` | Calcula punto tangente superior del pin: `(pin.bounds.center.x, pin.bounds.max.y + self.bounds.extents.y, pin.z)`. | Ninguno. | Llamado por `Traverse`. |
| `private IEnumerator MoveTo(Vector3 target, bool bounce)` | Interpola en `Update` usando `Time.deltaTime`: curva parabólica Bézier si `bounce` o caída cuadrática `0.12t + 0.88t²` si caída inicial; emite chispas de vuelo cada `0.045s` cuando `ShouldEmitFlightSpark()`. | Mueve `transform.position`, emite partículas en `GaltonEffects`. | Llamado por `Traverse`. |
| `private bool ShouldEmitFlightSpark()` | `true` si es `RandomOnly` o `CustomBehavior` cumple `HasCustomSpark`, `sizeFactor <= 0.75f` o `bounceFactor >= 1.4f`. | Ninguno. | Llamado por `MoveTo`. |

- **Lógica crítica (`BallController.cs`, L170–220 y L257–298 — Bucle de contactos e interpolación Bézier):**
```csharp
// Multi-contacto (Sticky + Bouncy Rage) y pago al llegar al slot:
int baseContacts = ball.RollContacts();
int contacts = baseContacts + spawner.GetRageBounces(batchSlot) - 1;
float rageBoost = spawner.GetRageTriggerBoost(batchSlot);
for (int contact = 0; contact < contacts; contact++) {
    float chanceMultiplier = contact >= baseContacts ? rageBoost : 1f;
    double appliedBonus = ball.AddPinBonus(pin.ResolveContactBonus(bonus, batchId, alternations, chain, chanceMultiplier, row, type));
    // ... Audio, Pulse, VFX, Mirror, NotifyPinHit y salto in-situ si quedan contactos ...
}
// Pago final al terminar la pirámide:
double slotMultiplier = board.GetMultiplier(column);
double reward = ball.ComputeReward(slotMultiplier + slotBonus) * rewardFactor * GameManager.Instance.PulseFactor(type);
double factor = 1d;
yield return ball.Resolve(this, result => factor = result);
reward *= factor;
GameManager.Instance.AddMoney(reward);
```

---

### `BallDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallDefinition.cs`](../Assets/Scripts/Balls/BallDefinition.cs) — `[CreateAssetMenu(menuName = "Bouncy Bally/Ball")] public class BallDefinition : ScriptableObject` (37 líneas). Enum anidado: `public enum BallRule { Standard, Alternating, Pulse }`.
- **Responsabilidad:** Asset de configuración Flyweight para cada tipo de bola (`Basic Ball` + 11 `ExtraBalls`).
- **Variables y configuración clave (`[SerializeField]` + getters públicos):** `customBehavior` (`BallBehaviour`), `RandomOnly`, `rule` (`BallRule`), `ruleAmount` (`0.25f`), `title`, `description`, `prefab` (`BallController`), `startsUnlocked`, `startingValue` (`1d`), `startingCount` (`3`), `startingSpeed` (`1f`), `batchCooldown` (`2.5f`), `displayColor`, `symbol` (`"B"`).
- **Ciclo de vida y métodos:** Ninguno (solo propiedades de lectura).

---

### `BallSpawner.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/BallSpawner.cs`](../Assets/Scripts/Balls/BallSpawner.cs) — `public class BallSpawner : MonoBehaviour` (691 líneas). Clase privada anidada: `private sealed class Result`.
- **Responsabilidad:** Orquestar el lanzamiento de las 4 tandas manuales (simples o divididas) y la 5.ª tanda automática (`AutoBatchIndex = 4`), la sustitución por bolas sorpresa (`RandomOnly`), los 3 efectos de tanda (`Dupliball`, `BouncyRage`, `Overclock`) con sus pity timers, la clonación (`Dupliball`/`Mirror`) hasta profundidad `4`, la expansión diferida del tablero y la serialización/reinicio de tandas.
- **Variables y configuración clave:**
  - Constantes: `MaxBatches = 4`, `AutoBatchIndex = 4`, `TotalSlots = 5`, `MaxCloneDepth = 4`.
  - `[SerializeField]` (`Mayne.unity`): `board` (`GaltonBoard`), `skillTree` (`SkillTreeController`), `batchBalls` (`BallDefinition[4]`), `secondaryBatchBalls` (`BallDefinition[4]`).
  - Eventos C#: `ConfigurationChanged`, `BatchCompleted` (`Action<double>`), `BallLanded` (`Action<int>`), `Launched` (`Action<bool>` — sin suscriptores actuales).
  - Propiedades: `PendingBalls`, `AutoBatchEnabled`, `Balls` (`IReadOnlyList<BallDefinition>` combinando `skillTree.Balls` + `Resources.LoadAll<BallDefinition>("ExtraBalls")`).
  - Estado interno: `states` (`BallBatchState[5]`), `results` (`Dictionary<int, Result>`), `economy`, `pendingBalls`, `nextBatch`, `availableBalls`, `cachedSpawnWait`, `cachedSpawnInterval`, `autoEnabled`, `batchEffects` (`[4]`), `effectPityTime` (`[4]`), `effectTimeLeft` (`[4]`).
- **Ciclo de vida de Unity:**
  - `Awake()` (L62–67): Ajusta arrays a longitud `MaxBatches` y crea las 5 `BallBatchState`.
  - `Start()` (L69–80): Cachea `economy`, se deshabilita si faltan dependencias, rellena ranuras nulas o bloqueadas con `FindBasicBall()` y emite `ConfigurationChanged`.
  - `Update()` (L669–690): Actualiza duración y *pity timer* de efectos temporales (`IsTimed`), avanza los 5 `BallBatchState`, relanza tandas bajo `Overclock` activo (`TryLaunch(i, false)`) y lanza el `Auto Batch` cuando está habilitado.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool IsFirstArrival(int id)` | `results.TryGetValue(id, out r) && r.landed == 0`. | Ninguno. | Llamado por `BallController.IsFirstArrival`. |
| `private BallDefinition FindBasicBall()` | Primer `BallDefinition` en `Balls` con `StartsUnlocked`. | Ninguno. | Llamado por `Start`, `GetBall`, `ResetForPrestige`, `ImportSaveState`. |
| `public bool IsBatchUnlocked(int index)` | `AutoBatchUnlocked` si `index == 4`, o `index < UnlockedBatches` para `0..3`. | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `GamePresentation`. |
| `public bool IsBatchSplit(int index)` | `IsBatchUnlocked(index) && index < economy.SplitBatches`. | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `BallBatchCard`. |
| `public BallDefinition GetBall(int index)` | `FindBasicBall()` en índice 4, `batchBalls[index]` en `0..3`, o `null`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`. |
| `public BallDefinition GetSecondaryBall(int index)` | `secondaryBatchBalls[index] ?? batchBalls[index]` en `0..3`. | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`. |
| `public BallDefinition GetBall(int index, int subSlot)` | Secundaria si `subSlot == 1 && IsBatchSplit(index)`, si no primaria. | Ninguno. | Llamado por `BatchConfigurationUI`. |
| `public BallBatchState GetState(int index)` | Devuelve `states[index]` si `0 <= index < 5`. | Ninguno. | Llamado por `BatchConfigurationUI`, `BallBatchCard`. |
| `public int GetBatchBallCount(int index)` | Suma `GetBallCount` de primaria y secundaria (o `GetAutoBatchCount` si índice 4). | Ninguno. | Llamado por `BallSpawner`, `BallBatchCard`. |
| `public float GetBatchCooldown(int index)` | Suma `GetCooldown` de primaria y secundaria (o `GetAutoBatchCooldown` si índice 4). | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `BallBatchCard`. |
| `public bool AssignBall(int index, BallDefinition type, int subSlot = 0)` | Valida índice, desbloqueo, `!RandomOnly`, fase `Ready` y membresía en `Balls`; asigna y emite `ConfigurationChanged`. | Cambia bola asignada a una tanda. | Llamado por `BatchConfigurationUI`. |
| `public bool CanLaunch(int index)` | Verifica `timeScale > 0`, placa/economía activas, `Ready`, bolas válidas, `pendingBalls + count <= maxActiveBalls`, y sin expansión de tablero bloqueada mientras haya bolas activas. | Ninguno. | Llamado por `TryLaunch`, `TryLaunchAutoBatch`, `BallBatchCard`. |
| `public bool TryLaunch(int index, bool manual = true)` | Delega `4` a `TryLaunchAutoBatch`; aplica expansión si `pendingBalls == 0`; inicia `states[index].TryBegin`; lanza corrutina `SpawnSplit` o `SpawnSingle`, SFX y `Launched`. | Inicia corrutina de spawn y audio. | Llamado por `GamePresentation`, `Update` (Overclock). |
| `public bool TryLaunchAutoBatch()` | Equivalente para `AutoBatchIndex` con `Basic Ball`, `manual = false` y sonido atenuado. | Inicia `SpawnSingle` y audio. | Llamado por `TryLaunch`, `Update`. |
| `public void ToggleAutoBatch()` | Invierte `autoEnabled` si `AutoBatchUnlocked` y emite `ConfigurationChanged`. | Pausa/reanuda Auto Batch. | Llamado por `BallBatchCard`. |
| `private int BeginResult(int slot, bool manual, int count)` | Crea `Result` con `id = ++nextBatch`, lo registra en `results` y suma `pendingBalls += count`. | Registra tanda en curso. | Llamado por `TryLaunch`, `TryLaunchAutoBatch`. |
| `private WaitForSeconds GetSpawnWait(float interval)` | Cachea y reutiliza `WaitForSeconds` mientras `interval` no cambie. | Evita GC si constante. | Llamado por `SpawnSingle`, `SpawnSplit`. |
| `private IEnumerator SpawnSingle(BallDefinition type, int count, int id, int slot)` | Instancia `count` bolas esperando `GetSpawnWait(spawnInterval)` entre ellas. | `SpawnBallInstance` escalonado. | Iniciado por `TryLaunch`, `TryLaunchAutoBatch`. |
| `private IEnumerator SpawnSplit(BallDefinition ballA, int countA, BallDefinition ballB, int countB, int id, int slot)` | Intercala A y B (`i % 2 == 0`) hasta completar `countA + countB`. | `SpawnBallInstance` intercalado. | Iniciado por `TryLaunch`. |
| `private void SpawnBallInstance(BallDefinition type, int id, int slot)` | Si no es auto, tira sustitución acumulada entre bolas `RandomOnly` desbloqueadas usando `BoostChance`; calcula margen sobre cámara, instancia prefab en `board.GetSpawnPosition(margin)` y llama `Setup` + `SetDefinitions`. | `Instantiate` de prefab de bola. | Llamado por `SpawnSingle`, `SpawnSplit`. |
| `public void RecordResult(int id, int column, double reward)` | Actualiza `landed`, `reward` y `edges` en `results[id]`, llama `board.NotifySlotLand` e invoca `BallLanded`. | Actualiza métricas y UI de histograma. | Llamado por `BallController.Traverse`. |
| `public void BallFinished(int id)` | Llama `states[slot].CompleteBall()`, decrementa `pendingBalls`; al finalizar la tanda (`Remaining == 0`) cierra `results`, llama `board.EndBatch`, `economy.ReportBatch`, `Progression.NotifyBatch`, `BatchCompleted` y `board.ApplyPendingExpansion()` si `pendingBalls == 0`. | Cierra tanda, notifica metas/UI y aplica expansión pendiente. | Llamado por `BallController.Finish`. |
| `public BatchEffectDefinition GetBatchEffect(int index)` | Retorna `batchEffects[index]` (`0..3`). | Ninguno. | Llamado por `BallSpawner`, `BatchConfigurationUI`, `BallBatchCard`. |
| `public List<BatchEffectDefinition> GetAvailableEffects()` | Crea lista con todos los efectos únicos desbloqueados en `settings.batchEffects`. | Asigna `List` cada llamada. | Llamado por `BatchConfigurationUI`. |
| `public bool AssignBatchEffect(int index, BatchEffectDefinition effect)` | Si `Ready` y efecto desbloqueado (o `null`), asigna, reinicia `pityTime`/`timeLeft` y emite `ConfigurationChanged`. | Cambia efecto de tanda. | Llamado por `BatchConfigurationUI`. |
| `private BatchEffectDefinition ActiveEffect(int slot)` | Devuelve el efecto asignado en `0..3` solo si está desbloqueado. | Ninguno. | Interno. |
| `public bool IsEffectActive(int slot)` | `ActiveEffect(slot) != null && effectTimeLeft[slot] > 0f`. | Ninguno. | Llamado por `BallBatchCard`. |
| `public float GetEffectTimeLeft(int slot)` | Tiempo restante no negativo del efecto temporal. | Ninguno. | Llamado por `BallBatchCard`. |
| `public float GetEffectChance(int slot)` | `Min(maxEffectiveChance, BoostChance(baseChance + bonus + pityGain * pityTime, GetBall(slot)))`. | Ninguno. | Llamado por `NotifyPinHit`, `BatchConfigurationUI`, `BallBatchCard`. |
| `private bool IsTimedActive(int slot, BatchEffectType type)` | `ActiveEffect(slot)` coincide con `type` y `effectTimeLeft[slot] > 0f`. | Ninguno. | Interno. |
| `public float GetSpeedMultiplier(int slot)` | Si `Overclock` activo: `Max(1f, overclockSpeedMultiplier + power * 0.2f)`, si no `1f`. | Ninguno. | Llamado por `BallController.MoveTo`. |
| `public float GetRechargeMultiplier(int slot)` | Si `Overclock` activo: `Max(1f, overclockRechargeMultiplier + power * 0.35f)`, si no `1f`. | Ninguno. | Llamado por `Update`. |
| `public int GetRageBounces(int slot)` | Si `BouncyRage` activo: `Clamp(1 + extraBounces + power, 1, 8)`, si no `1`. | Ninguno. | Llamado por `BallController.Traverse`. |
| `public float GetRageTriggerBoost(int slot)` | Si `BouncyRage` activo: `Max(1f, extraBounceTriggerBoost)`, si no `1f`. | Ninguno. | Llamado por `BallController.Traverse`. |
| `private static bool IsGhostBall(BallBase ball)` | Comprueba si `Appearance.Title` o `Definition.Title` contiene `"Ghost"` (`OrdinalIgnoreCase`). | Ninguno. | Interno (`IsGhostBall`). |
| `private static bool IsGhostBall(BallBase stats, BallDefinition fallbackType)` | Delega en la sobrecarga o comprueba `fallbackType.Title`. | Ninguno. | Llamado por `NotifyPinHit`, `TrySpawnMirrorDuplicate`, `SpawnDuplicate`. |
| `public void NotifyPinHit(BallController ball, int batchSlot, int batchId, int row, int column, bool right, float chanceMultiplier = 1f)` | Marca `HasTouchedPin`; evalúa `ActiveEffect(batchSlot)`: en `Dupliball` excluye `RandomOnly` y exige primer toque + sin duplicar (salvo Ghost) + `CloneDepth < 4`; en `BouncyRage`/`Overclock` activa o extiende duración, resetea pity y dispara SFX. | Puede clonar bola o activar estado temporal + SFX. | Llamado por `BallController.Traverse`. |
| `public bool TrySpawnMirrorDuplicate(BallController source, int slot, int batchId, int row, int column, bool right)` | Si hay cupo (`maxActiveBalls`), `CloneDepth < 4` y (`ghost || !HasDuplicated`), delega en `SpawnDuplicate` sin efecto de tanda (`0.75f` gain/alpha). | Instancia clon en sentido contrario. | Llamado por `BallController.Traverse`. |
| `private bool SpawnDuplicate(BallController source, BatchEffectDefinition effect, int slot, int batchId, int row, int column, bool right)` | Llama `states[slot].AddExtraBall()`, incrementa `pendingBalls`, calcula `gain` (`1f` si Ghost) y `alpha`, instancia clon en el pin actual con dirección `!right` y `CloneDepth + 1`. | `Instantiate` y configura clon transparente. | Llamado por `NotifyPinHit`, `TrySpawnMirrorDuplicate`. |
| `public void CancelAllActiveBalls()` | Detiene corrutinas de spawn, cancela y destruye todas las `BallController.ActiveControllers` de la escena, limpia `results` y pone `pendingBalls = 0`. | Destruye todas las bolas en vuelo. | Llamado por `ResetForPrestige`, `ImportSaveState`, `GameManager`. |
| `public void ResetForPrestige()` | Cancela bolas, reinicia los 5 `BallBatchState`, restaura `batchBalls` a Basic, limpia efectos/pity y activa `autoEnabled = true`, emitiendo `ConfigurationChanged`. | Reinicia spawner para nueva run. | Llamado por `GameManager.TryPrestige` y `ResetFullSaveState`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta nombres de bolas asignadas (primaria/secundaria), IDs de efectos y `autoEnabled`. | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data, BouncyBallySettings settings)` | Cancela bolas activas, reconstruye `states`, resuelve bolas/efectos desbloqueados y emite `ConfigurationChanged`. | Restaura configuración de tandas. | Llamado por `SaveSystem.TryLoad`. |
| `private BallDefinition ResolveAssignableBall(string key, BouncyBallySettings settings, BallDefinition fallback)` | Busca por `name` o `Title` en `Balls` y `settings.balls`; devuelve solo si no es `RandomOnly` y está desbloqueada. | Ninguno. | Llamado por `ImportSaveState`. |
| `private BatchEffectDefinition ResolveUnlockedEffect(string id, BouncyBallySettings settings)` | Busca `id` en `settings.batchEffects` y verifica desbloqueo. | Ninguno. | Llamado por `ImportSaveState`. |

---

## Módulo 4: Balls Behaviors (`Assets/Scripts/Balls/Behaviors/`)

Todos los 11 scripts heredan de `BallBehaviour` (`ScriptableObject`), carecen de callbacks `MonoBehaviour` y tienen activos asociados en `Assets/Balls/Behaviors/*.asset` (y su `BallDefinition` en `Assets/Resources/ExtraBalls/*.asset`).

### Valores reales configurados en los `.asset` de Comportamiento

| Behavior (`.cs` / `.asset`) | `TraitTag` | `speedFactor` | `sizeFactor` | `bounceFactor` | `rewardFactor` | `randomOnly` | `appearanceChance` | Parámetros propios en `.asset` |
|---|---|---:|---:|---:|---:|---|---|---|
| `BasketBallBehaviour` | `""` | `0.7` | `1` | `1.8` | `1` | `0` | `0` | `flatPinBonus: 0.25` |
| `BeachBallBehaviour` | `"FLOAT"` | `0.5` | `1.2` | `1` | `2` | `0` | `0` | — |
| `ChemicalBallBehaviour` | `"CHEM"` | `1` | `1` | `1` | `1` | `0` | `0` | `chemicalEveryContacts: 3`, `chemicalBonus: 0.5` |
| `ConstructorBallBehaviour` | `"PLAN"` | `1` | `1` | `1` | `1` | `1` | `0.02` | `plansPerLanding: 1` |
| `GamblerBallBehaviour` | `"SPIN"` | `1` | `1` | `1` | `1` | `1` | `0.02` | Ruleta (`0/1/5/10x`) |
| `GhostBallBehaviour` | `"GHOST"` | `2` | `0.6` | `1` | `0.5` | `0` | `0` | Sin límite de re-duplicación en `BallSpawner` |
| `GoldenBallBehaviour` | `"GOLD"` | `1` | `1` | `1` | `10` | `1` | `0.01` | Trigger de efecto Jackpot en `GaltonEffects` |
| `MarbleBallBehaviour` | `"RACE"` | `0.8` | `1` | `1` | `1` | `0` | `0` | `speedVariation: 0.6`, `raceWinnerFactor: 2` |
| `SteelBallBehaviour` | `"HEAVY"` | `0.2` | `1.3` | `0.3` | `3` | `0` | `0` | `HasHeavyLanding => true` |
| `StickyBallBehaviour` | `"STICKY"` | `0.8` | `1` | `1` | `1` | `0` | `0` | `contacts: 3`, `repeatContactChance: 0.3` |
| `TrickBallBehaviour` | `"TRICK"` | `1` | `1` | `1` | `1` | `0` | `0` | `firstBounceRight: 1` |

### Fichas individuales de los 11 Behaviours

1. **`BasketBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/BasketBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/BasketBallBehaviour.cs), 13 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Basket Ball")]`
   - Propiedad: `public override bool HasCustomSpark => true;`.
   - Método: `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` → emite 6 chispas naranjas `(1f, 0.55f, 0.1f)`.
2. **`BeachBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/BeachBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/BeachBallBehaviour.cs), 13 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Beach Ball")]`
   - Propiedad: `public override string TraitTag => "FLOAT";`.
   - Método: `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` → emite 5 chispas cian claro `(0.75f, 0.95f, 1f)`.
3. **`ChemicalBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/ChemicalBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/ChemicalBallBehaviour.cs), 44 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Chemical Ball")]`
   - Campos: `private static readonly List<BallBase> candidates` (`64`), `public int chemicalEveryContacts = 3`, `public double chemicalBonus = 0.5d`. Propiedades: `TraitTag => "CHEM"`, `HasCustomSpark => true`.
   - Métodos:
     - `public override void OnPinContact(BallBase ball, Pin pin, int contactCount)`: Cada `chemicalEveryContacts` golpes, recolecta bolas activas en la misma escena desde `BallBase.ActiveBalls` (o la propia bola si no hay otras), aplica `target.AddPinBonus(chemicalBonus)` y dispara `fx.PlayChemicalReaction(...)`.
     - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite 6 chispas `EmeraldGlow`.
4. **`ConstructorBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/ConstructorBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/ConstructorBallBehaviour.cs), 48 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Constructor Ball")]`
   - Campo: `public int plansPerLanding = 1`. Propiedades: `TraitTag => "PLAN"`, `HasCustomSpark => true`.
   - Métodos:
     - `public override void OnSetup(BallBase ball)`: Crea un `GameObject("Constructor hat")` hijo con `SpriteRenderer` amarillo copiando el sprite de la bola (`sortingOrder + 1`).
     - `public override IEnumerator ResolveLanding(BallBase ball, BallController controller, Action<double> done)`: Añade `BallPlans.Add(plansPerLanding)` y retorna factor `1d`.
     - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite 5 chispas `Gold`.
     - `public override void PlayLandingEffect(GaltonEffects fx, Vector3 position, Color color, double reward)`: Muestra callout `"+N PLAN!"` vía `fx?.SpawnSpecialCallout`.
5. **`GamblerBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/GamblerBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/GamblerBallBehaviour.cs), 26 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Gambler Ball")]`
   - Propiedades: `TraitTag => "SPIN"`, `HasCustomSpark => true`.
   - Métodos:
     - `public override IEnumerator ResolveLanding(BallBase ball, BallController controller, Action<double> done)`: Cede en `yield return GamblingPanel.Instance.Spin(ball, done)` (o `1d` si falta el panel).
     - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite dos ráfagas (`Danger` + `Gold`).
6. **`GhostBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/GhostBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/GhostBallBehaviour.cs), 14 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Ghost Ball")]`
   - Propiedades: `TraitTag => "GHOST"`, `HasCustomSpark => true`.
   - Método: `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` → 5 chispas azul pálido `(0.75f, 0.94f, 1f)`. *(La lógica especial de clonación ilimitada hasta profundidad 4 se ejecuta en `BallSpawner.IsGhostBall` por subcadena de título).*
7. **`GoldenBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/GoldenBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/GoldenBallBehaviour.cs), 14 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Golden Ball")]`
   - Propiedades: `TraitTag => "GOLD"`, `HasCustomSpark => true`.
   - Método: `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` → 7 chispas `Gold`.
8. **`MarbleBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/MarbleBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/MarbleBallBehaviour.cs), 31 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Marble Ball")]`
   - Campos: `public float speedVariation = 0.6f`, `public double raceWinnerFactor = 2d`. Propiedades: `TraitTag => "RACE"`, `HasCustomSpark => true`.
   - Métodos:
     - `public override void OnSetup(BallBase ball)`: Fija `ball.SpeedMultiplier = Max(0.25f, 1 + Random.Range(-speedVariation, speedVariation))`.
     - `public override IEnumerator ResolveLanding(BallBase ball, BallController controller, Action<double> done)`: Si `controller.IsFirstArrival`, invoca `done(raceWinnerFactor)` (`2d`); si no, `1d`.
     - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite 5 chispas cian `(0.45f, 0.9f, 1f)`.
9. **`SteelBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/SteelBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/SteelBallBehaviour.cs), 14 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Steel Ball")]`
   - Propiedades: `TraitTag => "HEAVY"`, `HasHeavyLanding => true` (activa shake y pulso URP al tocar pines en `GaltonEffects.PlayPin`).
   - Método: `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)` → 6 chispas metálicas `(0.86f, 0.88f, 0.90f)`.
10. **`StickyBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/StickyBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/StickyBallBehaviour.cs), 26 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Sticky Ball")]`
    - Campos: `public int contacts = 3`, `public float repeatContactChance = 0.3f`. Propiedades: `TraitTag => "STICKY"`, `HasCustomSpark => true`.
    - Métodos:
      - `public override int RollContacts(BallBase ball)`: Aplica `GameManager.Instance.BoostChance(repeatContactChance, ball.Definition)` y retorna `contacts` (`3`) si acierta o `1` si falla.
      - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite 6 chispas `EmeraldGlow`.
11. **`TrickBallBehaviour.cs`** ([`Assets/Scripts/Balls/Behaviors/TrickBallBehaviour.cs`](../Assets/Scripts/Balls/Behaviors/TrickBallBehaviour.cs), 19 LOC) — `[CreateAssetMenu(menuName = "BouncyBally/Behaviors/Trick Ball")]`
    - Campo: `public bool firstBounceRight = true`. Propiedades: `TraitTag => "TRICK"`, `HasCustomSpark => true`.
    - Métodos:
      - `public override bool OverrideDirection(int row, bool defaultRight)`: Fuerza `firstBounceRight` cuando `row == 0`.
      - `public override void PlayPinHitEffect(GaltonEffects fx, Vector3 position, Color color)`: Emite 6 chispas violeta `(0.85f, 0.35f, 1f)`.

---

## Módulo 5: Balls Types (`Assets/Scripts/Balls/Types/`)

### `BallPlans.cs`
- **Archivo y clase:** [`Assets/Scripts/Balls/Types/BallPlans.cs`](../Assets/Scripts/Balls/Types/BallPlans.cs) — `public static class BallPlans` (C# puro estático, 47 líneas).
- **Responsabilidad:** Almacén estático de **Planos de Constructor** (*Constructor Plans*), ganados al aterrizar `ConstructorBallBehaviour` o mediante recompensas Gacha y gastados en `PinModuleInventory` para mejorar módulos de pin.
- **Variables y configuración clave:** `private const string Key = "BouncyBally.ConstructorPlans"`, `private static int count`, `public static event Action Changed`, `public static int Count => count`.
- **Ciclo de vida / Inicialización:** `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetOnLoad()` limpia `count = 0; Changed = null;` (protección cuando se desactiva Domain Reload).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `private static void ResetOnLoad()` | Reinicia `count = 0` y limpia delegados de `Changed`. | Limpia estado estático entre sesiones del Editor. | Automático por runtime de Unity. |
| `public static void Reset()` | Pone `count = 0`, borra clave legada `PlayerPrefs.DeleteKey(Key)` y dispara `Changed?.Invoke()`. | Notifica `SaveSystem` y `PinWorkshopUI`. | Llamado por `GameManager.Awake` y `ResetFullSaveState`. |
| `public static void SetCount(int value)` | Fija `count = Math.Max(0, value)` y dispara `Changed?.Invoke()`. | Notifica listeners. | Llamado por `SaveSystem.TryLoad`. |
| `public static void Add(int amount)` | Suma `amount > 0` con guarda contra overflow (`int.MaxValue`) y dispara `Changed?.Invoke()`. | Incrementa planos y notifica. | Llamado por `ConstructorBallBehaviour`, `GameManager`. |
| `public static bool TrySpend(int amount)` | Si `amount > 0 && count >= amount`, resta `amount`, dispara `Changed?.Invoke()` y retorna `true`. | Descuenta planos y notifica. | Llamado por `PinModuleInventory.TryUpgradeModule`. |

---

## Módulo 6: Progression (`Assets/Scripts/Progression/`)

### `BatchEffectDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/BatchEffectDefinition.cs`](../Assets/Scripts/Progression/BatchEffectDefinition.cs) — `public enum BatchEffectType { Dupliball = 0, BouncyRage = 1, Overclock = 2 }` + `[CreateAssetMenu(menuName = "Bouncy Bally/Batch Effect")] public class BatchEffectDefinition : ScriptableObject` (41 líneas).
- **Responsabilidad:** Asset Flyweight que configura los parámetros de activación, *pity timer* y efectos de cada efecto asignable a una tanda (`Assets/Effects/*.asset`).
- **Variables y configuración clave (`public` en Inspector):** `id`, `title`, `symbol`, `description`, `icon`, `color`, `effectType`, `startsUnlocked`, `baseChance` (`0.01f`), `pityGainPerSecond`, `maxEffectiveChance` (`0.35f`), `duration` (`6f`), `extraBounces` (`1`), `extraBounceTriggerBoost` (`1.5f`), `duplicateGainFactor` (`0.5f`), `duplicateAlpha` (`0.55f`), `overclockSpeedMultiplier` (`1.6f`), `overclockRechargeMultiplier` (`2f`). Propiedad: `public bool IsTimed => effectType != BatchEffectType.Dupliball;`.
- **Ciclo de vida / Métodos:** Ninguno (solo la propiedad `IsTimed`).

---

### `BouncyBallySettings.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/BouncyBallySettings.cs`](../Assets/Scripts/Progression/BouncyBallySettings.cs) — `[CreateAssetMenu(menuName = "Bouncy Bally/Settings")] public class BouncyBallySettings : ScriptableObject` (54 líneas).
- **Responsabilidad:** Catálogo maestro y configuración global de balance del proyecto, expuesto como Service Locator estático mediante `BouncyBallySettings.Current`.
- **Variables y configuración clave (38 campos públicos + Service Locator):**
  - Estático: `private static BouncyBallySettings current;` → `public static BouncyBallySettings Current => current != null ? current : (current = Resources.Load<BouncyBallySettings>("BouncyBallySettings"));`.
  - Catálogos (`Assets/Resources/BouncyBallySettings.asset`): `gameTitle` (`"Bouncy Bally"`), `balls` (`12`), `skills` (`107`), `modifiers` (`16`), `challenges` (`37`), `gachas` (`6`, `[FormerlySerializedAs("capsules")]`), `batchEffects` (`3`). *(No existe campo `rewards`; las recompensas se enlazan dentro de cada Gacha.)*
  - Auto Batch (`5th Slot`): `autoBatchBaseValue` (`1d`), `autoBatchBaseCount` (`2`), `autoBatchBaseSpeed` (`0.45f`), `autoBatchBaseCooldown` (`7.0f`).
  - Inicio y tablero *(con valores reales en `.asset` entre paréntesis cuando difieren de C#)*: `startingMoney` (`0`), `startingRows` (`6` en C#, `3` en `.asset`), `boardWidth` (`0.78f`), `boardHeight` (`0.84f`), `pinScale` (`0.45f`), `ballScale` (`0.28f`), `slotHeight` (`0.48f`), `slotWidthRatio` (`0.96f`), `segmentDuration` (`0.34f`), `spawnInterval` (`0.11f`), `payoutMultiplier` (`0.65f` en C#, `1` en `.asset`), `maxActiveBalls` (`250`), `rechargeDuringFlight` (`true` en C#, `false` en `.asset`).
  - Tree and UI: `graphSize` (`(4000,2800)` en C#, `(8400,4400)` en `.asset`), `nodeSize` (`170`), `minimumZoom` (`0.22f` en C#, `0.24` en `.asset`), `maximumZoom` (`2`), `openingZoom` (`0.75f` en C#, `0.5` en `.asset`), `batchCardHeight` (`112`), `textSize` (`19`).
  - Pin Tweaker: `tuningStep` (`0.05f`), `tuningFirstCost` (`50000`), `tuningExponent` (`1.1f`), `pulseDuration` (`2f`).
  - Efectos: `effectIntensity` (`1.7f`), `shakeDistance` (`0.035f`), `particleBudget` (`900`).
- **Ciclo de vida / Métodos:** Ninguno (solo getter `Current`).

---

### `ChallengeDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/ChallengeDefinition.cs`](../Assets/Scripts/Progression/ChallengeDefinition.cs) — `public enum ChallengeMetric` (`0..14`: `Earned`, `BatchValue`, `ManualBatches`, `EdgeRatio`, `CompletedBatches`, `DistinctModules`, `UnlockedBalls`, `SkillLevels`, `UnlockedBatches`, `BoardRows`, `PrestigeCount`, `EdgeLandings`, `TotalPinLevels`, `UnlockedBatchEffects`, `SplitBatches`) + `[CreateAssetMenu(menuName = "Bouncy Bally/Goal")] public class ChallengeDefinition : ScriptableObject` (35 líneas).
- **Responsabilidad:** Definir una meta reclamable una sola vez (`Assets/Goals/Goal_01..37.asset`) que recompensa con `tickets` (Cores).
- **Variables y configuración clave (`public`):** `id`, `title`, `description`, `metric`, `target` (`1d`), `minimumSamples` (`0`, usado por `EdgeRatio`), `tickets` (`1`), `requiredSkill` (`SkillDefinition`).
- **Ciclo de vida / Métodos:** Ninguno.

---

### `GachaDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/GachaDefinition.cs`](../Assets/Scripts/Progression/GachaDefinition.cs) — `[CreateAssetMenu(menuName = "Bouncy Bally/Gacha")] [MovedFrom(true, "", "Assembly-CSharp", "CapsuleDefinition")] public class GachaDefinition : ScriptableObject` (15 líneas).
- **Responsabilidad:** Definir una cápsula Gacha cerrada (`Assets/Gacha/*.asset`): coste en tickets/cores, skill requerida y tabla de `RewardDefinition[]`.
- **Variables y configuración clave (`public`):** `id`, `title`, `color`, `ticketCost` (`1` en C#; `1..5` en assets), `requiredSkill`, `rewards` (`RewardDefinition[]`).
- **Ciclo de vida / Métodos:** Ninguno.

---

### `PinModifierDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/PinModifierDefinition.cs`](../Assets/Scripts/Progression/PinModifierDefinition.cs) — `public enum PinModifierEffect` (`0..9` implícitos + `10..15` explícitos: `AddBonus`, `LuckyBonus`, `Echo`, `Streak`, `Alternating`, `Chain`, `GoldenTouch`, `Splitter`, `Accelerator`, `Capacitor`, `Magnet = 10`, `Nova = 11`, `Gravity = 12`, `Mirror = 13`, `Vortex = 14`, `Jackpot = 15`) + `[CreateAssetMenu(menuName = "Bouncy Bally/Pin Modifier")] public class PinModifierDefinition : ScriptableObject` (38 líneas).
- **Responsabilidad:** Configurar un módulo equipable en pines (`Assets/Modifiers/*.asset`).
- **Variables y configuración clave (`public`):** `id`, `title`, `symbol`, `description`, `icon`, `color`, `effect`, `amount` (`1d`), `chance` (`0.2f`), `hitThreshold` (`3`), `biasSynergy` (`0.25f`).
- **Ciclo de vida / Métodos:** Ninguno.

---

### `ProgressionSystem.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/ProgressionSystem.cs`](../Assets/Scripts/Progression/ProgressionSystem.cs) — `public class ProgressionSystem : MonoBehaviour` + `internal static class ProgressionCatalog` (299 líneas).
- **Responsabilidad:** Registrar métricas de sesión/run, evaluar elegibilidad y reclamo de los 37 `ChallengeDefinition`s, gestionar el saldo de `Tickets` (Cores) y exportar/importar su estado. `ProgressionCatalog` centraliza validación de unicidad e IDs sobre catálogos.
- **Variables y configuración clave:**
  - Dependencias inyectadas: `game`, `inventory`, `config`.
  - Estado interno: `claimed` (`HashSet<string>`), `usedModules` (`HashSet<string>`), `earned`, `bestBatch`, `completedBatches`, `manualBatches`, `arrivals`, `edgeArrivals`, `changing` (guarda re-entrante).
  - Propiedades/Eventos: `Tickets`, `TotalClaimed`, `Ready`, `public event Action Changed;`.
- **Ciclo de vida de Unity:** Ninguno (inicializado vía `Initialize` desde `GameManager.Awake`).
- **Catálogo completo de métodos (`ProgressionSystem` + `ProgressionCatalog`):**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Initialize(GameManager game, PinModuleInventory inventory, BouncyBallySettings config)` | Si `!changing`, almacena las dependencias inyectadas. | Prepara sistema. | Llamado por `GameManager.Awake`. |
| `internal bool IsInitializedFor(GameManager owner, PinModuleInventory stock, BouncyBallySettings settings)` | Comprueba `Ready` e igualdad exacta de las 3 referencias. | Ninguno. | Llamado por `RewardCollection.Ready`. |
| `public void NotifyBatch(double reward, int count, int edgeCount, bool manual)` | Actualiza `bestBatch` y suma con saturación (`AddCount`) `completedBatches`, `manualBatches`, `arrivals` y `edgeArrivals`; emite `Changed`. | Actualiza métricas de tanda y dispara `Changed`. | Llamado por `BallSpawner.BallFinished`. |
| `public void NotifyModuleUse(PinModifierDefinition modifier)` | Valida unicidad en `config.modifiers`; si `usedModules.Add(modifier.id)` es nuevo, dispara `Changed`. | Registra módulo usado. | Llamado por `Pin.ResolveContactBonus`. |
| `public void NotifyEarned(double amount)` | Suma saturada en `earned` (`double.MaxValue`) y dispara `Changed`. | Actualiza total ganado. | Llamado por `GameManager.AddMoney`. |
| `public double Value(ChallengeDefinition challenge)` | Despacha las 15 métricas de `ChallengeMetric` (`Earned`..`SplitBatches`). | Ninguno. | Llamado por `CanClaim`, `ProgressionUI.Refresh`. |
| `private int CountUnlockedBalls()` | Cuenta bolas en `config.balls` donde `game.IsBallUnlocked`. | Ninguno. | Llamado por `Value`. |
| `private int CountSkillLevels()` | Suma `game.Tree.GetLevel(s)` sobre `config.skills`. | Ninguno. | Llamado por `Value`. |
| `private int CountPinLevels()` | Suma `pin.Level` por fila en `game.Board` (captura `ArgumentOutOfRangeException`). | Ninguno. | Llamado por `Value`. |
| `private int CountUnlockedBatchEffects()` | Cuenta efectos en `config.batchEffects` desbloqueados. | Ninguno. | Llamado por `Value`. |
| `public bool IsClaimed(ChallengeDefinition challenge)` | `ValidChallenge(challenge) && claimed.Contains(challenge.id)`. | Ninguno. | Llamado por `ProgressionUI.Refresh`. |
| `public bool CanClaim(ChallengeDefinition challenge)` | Comprueba unicidad, no reclamado, `requiredSkill`, límites válidos (`EdgeRatio` requiere `target <= 1` y `arrivals >= minimumSamples`) y `Value >= target`. | Ninguno. | Llamado por `Claim`, `ProgressionUI.Refresh`. |
| `public bool Claim(ChallengeDefinition challenge)` | Si `!changing && CanClaim`: registra `id` en `claimed`, suma `tickets`, dispara `Changed` y retorna `true`. | Otorga Cores y dispara `Changed`. | Llamado por `ProgressionUI`. |
| `public bool TrySpendTickets(int amount)` | Si `!changing && Ready && Tickets >= amount`, descuenta, dispara `Changed` y retorna `true`. | Gasta Cores y dispara `Changed`. | Llamado por `RewardCollection.TryOpen`. |
| `public void AddBonusTickets(int amount)` | Suma saturada hasta `int.MaxValue` y dispara `Changed`. | Otorga Cores (Prestigio). | Llamado por `GameManager.TryPrestige`. |
| `public void ResetRunMetrics()` | Pone a cero métricas de run y limpia `usedModules` (conserva `Tickets` y `claimed`), disparando `Changed`. | Reinicio parcial entre Ascensiones. | Llamado por `ResetAll`, `GameManager.TryPrestige`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta `tickets`, listas `claimedGoals`/`usedModules`, ganancias y contadores truncados a `int`. | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data)` | Restaura `Tickets`, sets y métricas sanitizadas; dispara `Changed`. | Restaura metas y tickets. | Llamado por `SaveSystem.TryLoad`. |
| `public void ResetAll()` | Pone `Tickets = 0`, limpia `claimed` y llama `ResetRunMetrics()`. | Borrado total de metas/cores. | Llamado por `GameManager.ResetFullSaveState`. |
| `private bool ValidChallenge(ChallengeDefinition challenge)` | Valida `Ready`, unicidad vía `ProgressionCatalog.Unique` y rango de `ChallengeMetric`. | Ninguno. | Interno. |
| `private static long AddCount(long current, int amount)` | Suma saturada contra `long.MaxValue`. | Ninguno. | Llamado por `NotifyBatch`. |
| `private void RaiseChanged()` | Activa `changing = true` en `try/finally`, invoca `Changed.GetInvocationList()` aislando excepciones por listener. | Ejecuta suscriptores `Changed`. | Interno. |
| `internal static bool Finite(double value)` *(Catalog)* | `!IsNaN && !IsInfinity`. | Ninguno. | Usado en `ProgressionSystem` / `RewardCollection`. |
| `internal static bool Unique<T>(T item, T[] catalog, Func<T, string> id)` *(Catalog)* | Comprueba pertenencia en `catalog` y unicidad exacta de `id` (`count == 1`). | Ninguno. | Usado en `ProgressionSystem` / `RewardCollection`. |
| `internal static bool Contains<T>(T item, T[] catalog)` *(Catalog)* | Búsqueda lineal por referencia `entry == item`. | Ninguno. | Usado en `ProgressionCatalog` / `RewardCollection`. |
| `internal static bool HasSkill(GameManager game, BouncyBallySettings config, SkillDefinition skill)` *(Catalog)* | Retorna `true` si `ReferenceEquals(skill, null)` (protegiendo contra *fake-null* destruidos), o si está en `config.skills` con nivel `> 0`. | Ninguno. | Usado en `ProgressionSystem`, `RewardCollection`. |

---

### `RewardCollection.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/RewardCollection.cs`](../Assets/Scripts/Progression/RewardCollection.cs) — `public class RewardCollection : MonoBehaviour` (253 líneas).
- **Responsabilidad:** Sistema de sorteos Gacha sin reemplazo sobre las 6 cápsulas definidas, con barajado criptográfico (Fisher-Yates + `RandomNumberGenerator`), ponderación por `Luck`, cobro seguro en tickets y persistencia global de IDs reclamados.
- **Variables y configuración clave:**
  - Dependencias inyectadas: `game`, `inventory`, `progress`, `config`.
  - Estado interno: `claimed` (`HashSet<string>`), `claimedOrder` (`List<string>`), `claimedView` (`ReadOnlyCollection<string>`), `opening` (guarda re-entrante).
  - Propiedades/Eventos: `ClaimedIds`, `Ready`, `public event Action<RewardDefinition> Opened;` (sin suscriptores actuales), `public event Action Changed;`.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Initialize(GameManager game, PinModuleInventory inventory, ProgressionSystem progress, BouncyBallySettings config)` | Si `!opening`, guarda dependencias. | Prepara sistema. | Llamado por `GameManager.Awake`. |
| `public int Remaining(GachaDefinition gacha)` | Retorna `Pool(gacha).Count`. | Aloca `List`/`HashSet` temporal. | Llamado por `ProgressionUI.Refresh`. |
| `public void FillRemainingTitles(GachaDefinition gacha, List<string> titles)` | Limpia `titles` y añade los títulos válidos del pool restante. | Rellena buffer externo. | Llamado por `ProgressionUI.AnimateCapsuleOpening`. |
| `public bool CanAffordWithTickets(GachaDefinition gacha)` | `ValidGacha(gacha) && gacha.ticketCost > 0 && progress.Tickets >= gacha.ticketCost`. | Ninguno. | Llamado por `CanPay`, `ProgressionUI`. |
| `public float Chance(GachaDefinition gacha, RewardDefinition reward)` | Calcula pesos efectivos con `Luck` en `Pool(gacha)` y devuelve fracción `weight / total`. | Aloca `List`/`HashSet` temporal. | Llamado por `ProgressionUI.Refresh`. |
| `public bool CanOpen(GachaDefinition gacha)` | `CanPay(gacha) && Pool(gacha).Count > 0`. | Aloca temporal. | Llamado por `ProgressionUI.Refresh`. |
| `public bool TryOpen(GachaDefinition gacha, out RewardDefinition reward)` | Baraja pool con RNG criptográfico, sortea por peso efectivo, registra `id`, cobra tickets (revierte `claimed` si falla el cobro), aplica `game.ApplyCollectionReward`, dispara `Opened` y `Changed`. | Gasta tickets, aplica mejora permanente y notifica. | Llamado por `ProgressionUI`. |
| `private static System.Random CreateCryptoRng()` | Toma 4 bytes de `RandomNumberGenerator.Create()` para sembrar `System.Random`. | E/S criptográfica mínima. | Llamado por `TryOpen`. |
| `private double EffectiveWeight(RewardDefinition item, double maxWeight)` | Aplica `w * (1 + luck * (1 - w / maxWeight))` si `luck > 0` y `w < maxWeight`. | Ninguno. | Llamado por `Chance`, `TryOpen`. |
| `private bool CanPay(GachaDefinition gacha)` | Verifica `ValidGacha`, `WorkshopUnlocked`, `requiredSkill` y `CanAffordWithTickets`. | Ninguno. | Llamado por `CanOpen`, `TryOpen`. |
| `private bool ValidGacha(GachaDefinition gacha)` | `Ready && ProgressionCatalog.Unique(gacha, config.gachas, item => item.id)`. | Ninguno. | Llamado por `CanAffordWithTickets`, `CanPay`, `Pool`. |
| `private List<RewardDefinition> Pool(GachaDefinition gacha)` | Construye lista filtrando `ValidReward`, no reclamados, deduplicados y `game.CanGrantCollectionReward`. | Asigna `List` y `HashSet`. | Llamado por `Remaining`, `FillRemainingTitles`, `Chance`, `CanOpen`, `TryOpen`. |
| `private bool ValidReward(RewardDefinition reward)` | Verifica `id` único entre todas las gachas, `weight > 0`, `amount > 0` finitos, y referencias válidas en catálogos. | Recorrido cuadrático sobre gachas. | Llamado por `Pool`. |
| `public void ExportSaveState(GameSaveData data)` | Copia `claimedOrder` a `data.claimedRewards`. | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data)` | Reconstruye `claimed`/`claimedOrder` desde `data.claimedRewards` y emite `Changed`. | Restaura historial reclamado. | Llamado por `SaveSystem.TryLoad`. |
| `public void ResetAll()` | Limpia `claimed`/`claimedOrder` y emite `Changed`. | Borra historial de recompensas. | Llamado por `GameManager.ResetFullSaveState`. |
| `private void RaiseOpened(RewardDefinition reward)` | Invoca `Opened.GetInvocationList()` con `try/catch` aislado. | Ejecuta listeners `Opened`. | Llamado por `TryOpen`. |
| `private void RaiseChanged()` | Invoca `Changed.GetInvocationList()` con `try/catch` aislado. | Ejecuta listeners `Changed`. | Llamado por `TryOpen`, `ImportSaveState`, `ResetAll`. |

- **Lógica crítica (`RewardCollection.cs`, L84–147 — Barajado y peso ajustado por `Luck`):**
```csharp
// Fisher-Yates con semilla CSPRNG antes del sorteo ponderado:
System.Random rng = CreateCryptoRng();
for (int i = pool.Count - 1; i > 0; i--) {
    int j = rng.Next(i + 1);
    (pool[i], pool[j]) = (pool[j], pool[i]);
}
// Bono de Luck inversamente proporcional al peso relativo del premio (favorece premios raros):
private double EffectiveWeight(RewardDefinition item, double maxWeight) {
    double w = item.weight;
    if (game == null || maxWeight <= 0d) return w;
    float luck = game.GetLuck();
    if (luck <= 0f || w >= maxWeight) return w;
    double rarityRatio = 1d - (w / maxWeight);
    return w * (1d + luck * rarityRatio);
}
```

---

### `RewardDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Progression/RewardDefinition.cs`](../Assets/Scripts/Progression/RewardDefinition.cs) — `public enum CollectionRewardEffect` (`Modifier = 0`, `BallValue = 1`, `RewardFactor = 2`, `PinBonus = 3`, `SlotBonus = 4`, `UnlockBall = 5`, `LuckBonus = 6`, `CooldownBoost = 7`, `BallSpeed = 8`, `BonusPlans = 9`) + `[CreateAssetMenu(menuName = "Bouncy Bally/Reward")] public class RewardDefinition : ScriptableObject` (28 líneas).
- **Responsabilidad:** Asset de datos que describe un premio único dentro de las cápsulas Gacha (`Assets/Rewards/*.asset`).
- **Variables y configuración clave (`public`):** `id`, `title`, `description`, `effect`, `modifier` (`PinModifierDefinition`), `ball` (`BallDefinition`), `amount` (`1d`), `weight` (`1f`).
- **Ciclo de vida / Métodos:** Ninguno.

---

## Módulo 7: Skills (`Assets/Scripts/Skills/`)

### `SkillAction.cs`
- **Archivo y clase:** [`Assets/Scripts/Skills/SkillAction.cs`](../Assets/Scripts/Skills/SkillAction.cs) — `public abstract class SkillAction : ScriptableObject` (11 líneas).
- **Responsabilidad:** Clase base Command/Strategy para habilidades personalizadas (`SkillEffect.Custom`). *(Sin implementaciones concretas actuales en `Assets/Scripts/`).*
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public virtual bool CanApply(GameManager game, SkillDefinition skill)` | `=> game != null;`. | Ninguno. | Llamado por `GameManager.CanApplySkill`. |
| `public abstract void Apply(GameManager game, SkillDefinition skill);` | Contrato abstracto para aplicar la mejora sin mutar el SO. | Depende de subclase. | Llamado por `GameManager.ApplySkill`. |

---

### `SkillDefinition.cs`
- **Archivo y clase:** [`Assets/Scripts/Skills/SkillDefinition.cs`](../Assets/Scripts/Skills/SkillDefinition.cs) — `public enum SkillEffect` (valores `0..15` y `18..26`; **hueco en `16` y `17`**) + `[CreateAssetMenu(menuName = "Bouncy Bally/Skill")] public class SkillDefinition : ScriptableObject` (222 líneas).
- **Responsabilidad:** Asset encapsulado (`[SerializeField] private`) para cada nodo del árbol de habilidades (`Assets/Skills/**/*.asset`), con cálculo de coste exponencial base y formato descriptivo para UI.
- **Variables y configuración clave:**
  - Serializados + getters: `icon` (`Icon`), `title` (`Title`), `description` (`Description`), `effect` (`Effect`), `targetBalls` (`TargetBalls`), `unlockBall` (`UnlockBall`), `customAction` (`CustomAction`), `targetEffect` (`TargetEffect`), `unlockEffect` (`UnlockEffect`), `amountPerLevel` (`AmountPerLevel`), `firstCost` (`12f`), `costGrowth` (`2f`), `maxLevel` (`2`), `position` (`Position`), `prerequisite` (`Prerequisite`), `prerequisiteLevel` (`PrerequisiteLevel`).
  - Propiedades calculadas: `IsBoardSkill`, `IsAutoBatchSkill` (`19..23`), `IsBatchEffectSkill` (`24..26`), `RelatedEffect`, `IsSingleLevel` (`UnlockBall`, `AutoLaunch`, `PinTweaker`, `Workshop`, `UnlockBatch`, `UnlockBatchEffect`), `MaxLevel` (`1` si `IsSingleLevel`, si no `maxLevel`), `SectionBall`.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public double CostAt(int level)` | `Math.Ceiling(firstCost * Math.Pow(Math.Round(costGrowth, 6), level))` (ver nota crítica: no aplica descuento de Prestigio). | Ninguno. | Llamado por `GameManager.GetSkillCost`, `SkillTreeController.GetSkillCost`, `Details`. |
| `public string Details(int level, bool complete, GaltonBoard board)` | Construye con `StringBuilder` cabecera `"Level X/Y | scope"`, descripción específica según `SkillEffect`, filas del tablero si aplica, `"Cost: $" + CostAt(level)` y prerrequisito. | Asigna string vía `StringBuilder`. | Llamado por `SkillTreeController.Refresh`. |
| `private string TargetBallsLabel()` | Une nombres de `targetBalls` separados por `", "`. | Asigna string si >1 bola. | Llamado por `Details`. |
| `private string PowerHint()` | Texto de pista según `RelatedEffect.effectType` (`Dupliball`, `BouncyRage`, `Overclock`). | Ninguno. | Llamado por `Details`. |
| `public string DisplaySymbol()` | Mapea los 25 `SkillEffect` a una sigla corta (`"NEW"`, `"FX"`, `"AUTO"`, `"ROW"`, `"x2"`, `"WS"`, `"LCK"`, etc.) cuando no hay `Icon`. | Ninguno. | Llamado por `SkillNodeUI.Refresh`. |

---

### `SkillTreeController.cs`
- **Archivo y clase:** [`Assets/Scripts/Skills/SkillTreeController.cs`](../Assets/Scripts/Skills/SkillTreeController.cs) — `public class SkillTreeController : MonoBehaviour` (336 líneas).
- **Responsabilidad:** Controlar la lógica del árbol de 107 habilidades, niveles comprados, selección y compra de nodos, refresco de `SkillNodeUI` / `SkillTreeLines`, enfoque/zoom vía `UIDragArea` y exportación/importación de niveles.
- **Variables y configuración clave:**
  - Singleton: `public static SkillTreeController Instance { get; private set; }`, `IsAnyOpen => Instance != null && Instance.IsOpen`.
  - `[SerializeField]` (`Mayne.unity`): `balls`, `skills`, `game`, `window`, `graph`, `viewport`, `drag` (`UIDragArea`), `connections` (`SkillTreeLines`), `nodeViews` (`SkillNodeUI[107]`), `closeButton`, `fitButton`, `buyButton`, `title`, `description`, `price`, `balanceText`.
  - Propiedades: `Window`, `Balls`, `Skills`, `IsOpen`.
  - Estado interno: `levels` (`Dictionary<SkillDefinition, int>`), `selected`, `initialized`, `openedBefore`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L32–39): Fija `Instance = this`; sobrescribe `balls` y `skills` desde `BouncyBallySettings.Current`.
  - `OnDestroy()` (L322–335): Limpia `Instance`; desuscribe `drag.ZoomChanged`, `game.MoneyChanged`, `game.ProgressChanged` y listeners de los 3 botones.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool Initialize()` | Idempotente; enlaza los 107 `nodeViews`, configura visibilidad inicial, conecta `SkillTreeLines`, llama `EnsureWindowBlocksRaycasts()`, configura `UIDragArea`, registra eventos/botones y oculta `window`. | Registra eventos y prepara el grafo UI. | Llamado por `GamePresentation.Start`. |
| `private void EnsureWindowBlocksRaycasts()` | Activa `raycastTarget = true` en la `Image` de `window`. | Bloquea clics hacia el tablero detrás del modal. | Llamado por `Initialize`, `Open`. |
| `private void Fit()` | Delega en `drag.ResetView()`. | Reencuadra el árbol. | Listener de `fitButton`. |
| `public void Open()` | Muestra `window` encima, en primera apertura enfoca `(0.06, 0.49)` al `openingZoom`, selecciona una raíz válida si falta, llama `Refresh()` y `OnZoomChanged()`. | Abre ventana del árbol. | Llamado por `GamePresentation.OpenSkills`. |
| `public void Close()` | Desactiva `window`. | Cierra ventana del árbol. | Listener de `closeButton`, `GamePresentation`. |
| `public void ResetLevels()` | Limpia `levels`; si el árbol está cerrado oculta manualmente nodos que dejan de ser visibles; llama `Refresh()` y `OnZoomChanged()`. | Reinicia niveles de habilidades. | Llamado por `GameManager.TryPrestige` y `ResetFullSaveState`. |
| `public void ExportSaveState(GameSaveData data)` | Exporta pares `(skill.name, level)` para niveles `> 0`. | Escribe en DTO. | Llamado por `SaveSystem.SaveNow`. |
| `public void ImportSaveState(GameSaveData data)` | Limpia `levels`, resuelve cada clave por `s.name` (fallback `s.Title`), acota a `MaxLevel`, actualiza visibilidad de nodos y refresca. | Restaura progreso del árbol. | Llamado por `SaveSystem.TryLoad`. |
| `private bool IsSkillVisible(SkillDefinition skill)` | `GetLevel(skill) > 0 || MeetsRequirement(skill)`. | Ninguno. | Interno. |
| `public int GetLevel(SkillDefinition skill)` | Consulta `levels[skill]` (`0` por defecto). | Ninguno. | Llamado por `ProgressionSystem`, `SkillNodeUI`, interno. |
| `public bool MeetsRequirement(SkillDefinition skill)` | Comprueba desbloqueo de `SectionBall` y nivel/completado de `Prerequisite` dentro de `skills`. | Ninguno. | Llamado por `SkillNodeUI`, `SkillTreeLines`, interno. |
| `public bool IsComplete(SkillDefinition skill)` | `GetLevel(skill) >= skill.MaxLevel || game.IsSkillAtCap(skill)`. | Ninguno. | Llamado por `SkillNodeUI`, `SkillTreeLines`, interno. |
| `public double GetSkillCost(SkillDefinition skill)` | Consulta `game.GetSkillCost(skill, level)` (incluye descuento de Prestigio). | Ninguno. | Llamado por `SkillNodeUI`, `CanBuy`, `BuySelected`, `Refresh`. |
| `public bool CanBuy(SkillDefinition skill)` | Valida existencia, no completado, requisitos, `game.CanApplySkill`, referencias de desbloqueo/efecto y `Money >= cost`. | Ninguno. | Llamado por `BuySelected`, `Refresh`, `SkillNodeUI`, `SkillTreeLines`. |
| `public void Select(SkillDefinition skill)` | Si está en `skills` y es visible, fija `selected = skill`, llama `Refresh()` y `OnZoomChanged()`. | Actualiza inspector lateral. | Llamado por `Buy`, `SkillNodeUI`. |
| `public void Buy(SkillDefinition skill)` | Llama `Select(skill); BuySelected();` (Nota: si `Select` rechaza `skill`, `BuySelected` intenta comprar la selección previa). | Posible compra de habilidad. | Llamado por `SkillNodeUI.OnPointerClick` (doble clic). |
| `private void BuySelected()` | Si `CanBuy(selected)` y `TrySpendMoney`: sube `levels[bought]`, ejecuta `game.ApplySkill`, reproduce SFX/celebración en nodo y partículas en tablero, y llama `Refresh()`. | Compra mejora y dispara efectos. | Listener de `buyButton` y `Buy`. |
| `private void Refresh()` | Sale si cerrado; actualiza `balanceText`, cada `SkillNodeUI`, LOD por zoom, `SkillTreeLines`, y rellena panel lateral (`title`, `description`, `price`, `buyButton`). | Redibuja todo el árbol visible. | Llamado por eventos y acciones del árbol. |
| `private void OnZoomChanged(float zoom)` | Pasa `zoom` a `connections.SetZoom(zoom)` y a `ApplyZoomLOD(zoom)` en cada nodo activo. | Adapta grosor de líneas y LOD de nodos. | Suscrito a `drag.ZoomChanged`, `Open`, `Refresh`. |

---

## Módulo 8: UI (`Assets/Scripts/UI/`) — Parte 1 de 2

### `BallBatchCard.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/BallBatchCard.cs`](../Assets/Scripts/UI/BallBatchCard.cs) — `public class BallBatchCard : MonoBehaviour` (321 líneas).
- **Responsabilidad:** Tarjeta del HUD correspondiente a una tanda (`0..3` manuales o `4` Auto Batch), mostrando progreso de recarga/caída, estadísticas de bolas/efecto activo y botón de lanzamiento/pausa con caché por comparación de cambios (*dirty-checking*).
- **Variables y configuración clave:**
  - `[SerializeField]` (`Mayne.unity` en `Batch 1..4` y `Auto Batch`): `batchIndex` (`Range(0,4)`), `spawner`, `presentation`, `fill` (`Image`), `identity` (`Image`), `launch` (`Button`), `auto` (`Button`), `label`, `autoLabel`, `title`, `details` (`TMP_Text`).
  - Constante: `ReadyPopDuration = 0.26f`.
  - Propiedades: `BatchIndex`, `IsAutoBatch` (`batchIndex == 4`), `Rect`.
  - Estado interno: `symbolText` (buscado por `identity.transform.Find("Symbol")`), `initialized`, `hasLastPhase`, `lastPhase`, `readyPopTimer`, y 18 campos de caché (`hasRenderCache`, `cachedBall`, `cachedBallB`, `cachedEffect`, `cachedPhase`, `cachedAutoOn`, `cachedSplit`, `cachedCanLaunch`, `cachedEffectActive`, `cachedRemaining`, `cachedCooldownTenths`, `cachedEffectTimeTenths`, `cachedCount`, `cachedConfigCooldownTenths`, `cachedValueA`, `cachedValueB`, `cachedRewardFactor`, `cachedEffectChance`).
- **Ciclo de vida de Unity:**
  - `OnEnable()` (L65–68): Invalida la caché (`hasRenderCache = false`).
  - `Update()` (L83–113): Consulta `RefreshTextIfChanged`; si hubo cambios, recalcula color de contraste `symbolText` (`GaltonTheme.TextColorFor`) y tinte de barra `fill.color`; actualiza `UpdateReadyPop` y barra de progreso (`fill.fillAmount` o `anchorMax.x`).
  - `OnDestroy()` (L315–320): Limpia listeners de `launch` y `auto`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool Initialize()` | Idempotente; enlaza `Launch` y `ToggleAuto`, busca hijo `"Symbol"`, reinicia caché y `readyPopTimer`. | Enlaza botones. | Llamado por `GamePresentation.Start`. |
| `private void Launch()` | Si `IsAutoBatch`, `spawner.ToggleAutoBatch()`; si no, `presentation.RequestLaunch(batchIndex)`. | Lanza tanda o alterna Auto. | Listener de `launch`. |
| `private void ToggleAuto()` | Si `IsAutoBatch`, `spawner.ToggleAutoBatch()`. | Alterna Auto Batch. | Listener de `auto`. |
| `public void SetVisible(bool value)` | `gameObject.SetActive(value)`. | Muestra/oculta tarjeta en HUD. | Llamado por `GamePresentation.Refresh`. |
| `private bool RefreshTextIfChanged(GameManager game, BallDefinition ball, BallBatchState state)` | Compara estado/stats actuales contra 18 campos cacheados (`cachedEffectChance == effectChance` exacto en float); si difiere, actualiza caché, llama `DrawAutoBatch` o `DrawManualBatch` y retorna `true`. | Puede redibujar textos y provocar allocaciones. | Llamado por `Update`. |
| `private void DrawAutoBatch(GameManager game, BallDefinition ball, BallBatchState state)` | Formatea título `"AUTO BATCH"`, color mezclado `0.35`, detalles (`count`, `value`, `cd`, `xMult`), botón `auto` (`"AUTO ON/OFF"`) y etiqueta de fase. | Actualiza TMP e imágenes. | Llamado por `RefreshTextIfChanged`. |
| `private void DrawManualBatch(GameManager game, BallDefinition ball, BallBatchState state)` | Formatea tanda simple o dividida (`A + B`), añade badge `<color=#...>[symbol]</color>` y probabilidad/duración del `BatchEffect`, oculta `auto` y actualiza `"LAUNCH [N]"`. | Actualiza TMP, colores e interactividad. | Llamado por `RefreshTextIfChanged`. |
| `private void UpdateReadyPop(BallBatchPhase phase)` | Dispara pulso `0.26s` al pasar a `Ready` en tandas manuales; escala con seno amortiguado (`unscaledDeltaTime`) salvo `ReducedMotion`. | Anima `transform.localScale`. | Llamado por `Update`. |

---

### `BatchConfigurationUI.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/BatchConfigurationUI.cs`](../Assets/Scripts/UI/BatchConfigurationUI.cs) — `public class BatchConfigurationUI : MonoBehaviour` (556 líneas). Subtipos privados: `BatchSlot`, `BallChoice`, `EffectChoice` y `ChoiceHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler`.
- **Responsabilidad:** Ventana modal para asignar tipos de bola desbloqueados a las 4 tandas (con soporte de sub-ranuras A/B en Split Batch), previsualizar estadísticas por *hover* y abrir el sub-selector de `BatchEffectDefinition`.
- **Variables y configuración clave:**
  - `[SerializeField]`: `game`, `spawner`, `root`, `openButton`, `closeButton`, `slots` (`[4]`), `secondarySlots` (`[4]`), `choices` (`[9]`, omite las 3 bolas `RandomOnly`), `hint` (`TMP_Text`), `effectSlots` (`[4]`), `effectPickerRoot`, `effectPickerTitle`, `effectPickerCloseButton`, `effectNoneButton`, `effectChoices` (`[3]`).
  - Propiedad: `public bool IsOpen => root != null && root.activeSelf;`.
  - Estado interno: `pickerBatch`, `slotFullMaxX`, `slotSplitMaxX`, `selected`, `selectedSubSlot`, `hoveredBall`, `initialized`, `lastObservedBatch`, `lastObservedPhase`, `lastObservedReadyMask`.
- **Ciclo de vida de Unity:**
  - `ChoiceHoverRelay.OnPointerEnter/Exit` (L69–70): Notifican `SetHoveredBall`/`ClearHoveredBall`.
  - `Update()` (L540–548): Mientras `IsOpen`, vigila cambios de fase del slot seleccionado o de la máscara de disponibilidad (`ComputeReadyMask()`) y llama `Refresh()`.
  - `OnDestroy()` (L550–555): Desuscribe `game.ProgressChanged` y `spawner.ConfigurationChanged` *(sin limpiar listeners de botones `onClick`)*.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `ChoiceHoverRelay.Bind(BatchConfigurationUI target, BallDefinition ballDef)` | Guarda dueño y bola asociada al botón de elección. | Ninguno. | Llamado por `Initialize`. |
| `public bool Initialize()` | Idempotente; mide anclas `slotFullMaxX`/`slotSplitMaxX`, configura auto-size de TMPs, adjunta `ChoiceHoverRelay`, enlaza botones de slots, bolas, efectos y modal, y suscribe eventos de `game`/`spawner`. | Registra múltiples lambdas en botones; oculta `root`. | Llamado por `GamePresentation.Start`. |
| `private void Open()` | Llama `GamePresentation.Instance.OpenBatchConfiguration(root)` y `Refresh()`. | Abre panel de configuración. | Listener de `openButton`. |
| `public void Close()` | Limpia `hoveredBall`, llama `CloseEffectPicker()` y oculta `root`. | Cierra ventana y sub-picker. | Listener de `closeButton`, `GamePresentation`. |
| `private bool IsReady(int index)` | `spawner.IsBatchUnlocked(index) && state.Phase == BallBatchPhase.Ready`. | Ninguno. | Interno. |
| `private void OpenEffectPicker(int index)` | Si el slot está `Ready` y hay efectos desbloqueados, fija `pickerBatch = index`, muestra `effectPickerRoot` al frente y refresca. | Abre sub-ventana de efectos. | Listener de `effectSlots[i]`. |
| `private void CloseEffectPicker()` | Pone `pickerBatch = -1` y desactiva `effectPickerRoot`. | Oculta sub-ventana. | Listener de `effectPickerCloseButton`, `Close`, `PickEffect`. |
| `private void PickEffect(BatchEffectDefinition effect)` | Asigna efecto vía `spawner.AssignBatchEffect(pickerBatch, effect)`, cierra picker si tuvo éxito y refresca. | Equipa/quita efecto de tanda. | Listener de `effectChoices` y `effectNoneButton`. |
| `private void RefreshEffects(List<BatchEffectDefinition> available)` | Actualiza botones de efecto en cada tanda, auto-cierra el picker si la tanda dejó de estar `Ready`, y rellena probabilidad y explicación de cada `EffectChoice`. | Actualiza UI de efectos. | Llamado por `Refresh`. |
| `private string BuildEffectExplanation(BatchEffectDefinition effect)` | Formatea explicación específica según `BouncyRage`, `Overclock`, `Dupliball` o descripción base usando `GetEffectPowerLevel`. | Asigna strings. | Llamado por `RefreshEffects`, `UpdateHint`. |
| `private void Refresh()` | Muestra `openButton` si hay `>=2` bolas desbloqueadas o `>=1` efecto; ajusta anclas divididas en `slots[i]`/`secondarySlots[i]`; actualiza textos de elección y llama `RefreshEffects` + `UpdateHint`. | Redibuja toda la UI del modal. | Llamado por eventos, `Update`, interacciones. |
| `private void SetHoveredBall(BallDefinition ball)` | Fija `hoveredBall` y actualiza `UpdateHint` si el panel está abierto. | Actualiza texto de ayuda. | Llamado por `ChoiceHoverRelay`. |
| `private void ClearHoveredBall(BallDefinition ball)` | Limpia `hoveredBall` si coincide y actualiza `UpdateHint`. | Actualiza texto de ayuda. | Llamado por `ChoiceHoverRelay`. |
| `private void UpdateHint(bool ready, float batchCd)` | Muestra stats de `hoveredBall`, o bien descripción, estado (`READY`/`COOLING`), cooldown y efecto equipado del slot seleccionado. | Actualiza `hint.text`. | Llamado por `Refresh`, hover. |
| `private string BuildBallStatsLine(BallDefinition ball)` | Formatea `Val | Qty | Spd | CD` + `Mult`, `Pin` y `GetBallTraitTag`. | Asigna string. | Llamado por `UpdateHint`, `BuildChoiceLabel`. |
| `private string BuildChoiceLabel(BallDefinition ball, bool available, bool isSelected)` | Construye etiqueta rich-text de 3 líneas con estado (`LOCKED`/`SELECTED`/`READY`) y estadísticas. | Asigna string. | Llamado por `Refresh`. |
| `private static string GetBallTraitTag(BallDefinition ball, BallBehaviour behavior)` | Obtiene `behavior.TraitTag`; fallback por subcadena `"Ghost"`/`"Sticky"` en `Title`, o `"Alternating"`/`"Pulse"`. | Ninguno. | Llamado por `BuildBallStatsLine`. |
| `private int ComputeReadyMask()` | Bitmask `1 << i` de los slots en estado `Ready`. | Ninguno. | Llamado por `Update`. |

---

### `DistributionChart.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/DistributionChart.cs`](../Assets/Scripts/UI/DistributionChart.cs) — `[RequireComponent(typeof(CanvasRenderer))] public class DistributionChart : MaskableGraphic` (108 líneas).
- **Responsabilidad:** Renderizar un histograma de barras degradadas en uGUI con los últimos 128 aterrizajes registrados por columna y sincronizar las etiquetas `TMP_Text[]` debajo de cada columna.
- **Variables y configuración clave:** `[SerializeField] private TMP_Text[] slotLabels;`, `[SerializeField] private TMP_Text summary;`, `recent` (`Queue<int>` max 128), `counts` (`int[9]`), `slots` (`7`), `board`.
- **Ciclo de vida / Callbacks gráficos:** `protected override void OnPopulateMesh(VertexHelper vh)` (L71–96): Limpia malla, dibuja línea base de `2px` en `GaltonTheme.Line` y por cada slot genera un quad degradado (`Surface` → color del multiplicador) y un remate superior de `3px` si `counts[i] > 0`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void SetBoard(GaltonBoard value)` | Guarda `board`, llama `SetSlots(board.Rows + 1)`, `RefreshLabels()` y `SetVerticesDirty()`. | Recalcula barras y etiquetas. | Llamado por `ProgressionUI.BoardChanged`. |
| `public void SetSlots(int value)` | Acota `slots` a `[2, 9]`; si cambió, vacía `recent` y `counts`; refresca etiquetas y malla. | Limpia historial al cambiar filas. | Llamado por `SetBoard`. |
| `public void AddResult(int column)` | Encola `column`, incrementa `counts[column]`, expulsa el más antiguo si `recent.Count > 128`, refresca etiquetas y malla. | Actualiza histograma y TMP. | Llamado por `ProgressionUI.RecordLanding`. |
| `private void RefreshLabels()` | Actualiza `summary` (`recent.Count/128`) y posiciona/formatea cada `slotLabels[i]` activo (`"xMult\nCount | %"`). | Asigna textos y anclas X. | Llamado por `SetBoard`, `SetSlots`, `AddResult`. |
| `private static void AddQuad(VertexHelper vh, float x, float y, float w, float h, Color bottom, Color top)` | Emite 4 vértices y 2 triángulos en `VertexHelper`. | Construye geometría de barra. | Llamado por `OnPopulateMesh`. |

---

### `GaltonTheme.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/GaltonTheme.cs`](../Assets/Scripts/UI/GaltonTheme.cs) — `public static class GaltonTheme` (180 líneas).
- **Responsabilidad:** Paleta cromática central ("Obsidian Brass Foundry"), cálculo de contraste WCAG según luminancia lineal Rec.709, mapeo de color por rama de habilidades, carga de fuente `Roboto-Bold SDF` y generación procedural de sprites (`Glow`, `Disc`, `Card` 9-slice).
- **Variables y configuración clave:** 22 campos `public static readonly Color` (`Background`, `Surface`, `SurfaceDeep`, `CardSurface`, `Locked`, `LockedText`, `Ink`, `Muted`, `MutedLocked`, `Accent`, `SoftAccent`, `Peach`, `Gold`, `Emerald`, `EmeraldGlow`, `Danger`, `DangerBg`, `UnaffordableText`, `SkillLocked`, `SkillLockedText`, `Violet`, `Line`); propiedades estáticas cacheadas `Font`, `Glow` (`128x128`), `Disc` (`64x64`), `Card` (`128x128`, borde 9-slice `20px`).
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static Color TextColorFor(Color background, float spriteMultiplier = 0.87f)` | Convierte sRGB→Lineal (`SrgbToLinear`), calcula luminancia Rec.709 y retorna `Background` si `> 0.175f`, si no `Ink`. | Ninguno. | Llamado por `BallBatchCard`, `SlotView`, `SkillNodeUI`. |
| `public static Color ReadableTint(Color tint, float minLinearLuminance = 0.28f)` | Si la luminancia lineal es inferior al umbral, interpola `tint` hacia `Ink`. | Ninguno. | Llamado por `BallBatchCard`. |
| `public static Color BranchColor(SkillDefinition skill)` | Delega en la sobrecarga con `EmeraldGlow`. | Ninguno. | Llamado por `SkillNodeUI`. |
| `public static Color BranchColor(SkillDefinition skill, Color fallback)` | Prioriza `RelatedEffect.color` → `Accent` (AutoBatch) → `UnlockBall.DisplayColor` → `SectionBall.DisplayColor` → `Gold` (Board/Workshop/PinTweaker) → `fallback`. | Ninguno. | Llamado por `BranchColor`, `GaltonSceneBuilder`. |
| `private static float SrgbToLinear(float c)` | Transferencia estándar IEC 61966-2-1 (`c / 12.92` o `Pow((c+0.055)/1.055, 2.4)`). | Ninguno. | Llamado por `TextColorFor`, `ReadableTint`. |
| `private static Sprite CreateShape(int width, int height, float radius, float pixelsPerUnit, Vector4 border)` | Generador SDF por píxel con antialiasing cuadrático, gradiente vertical, micro-grano determinista, bisel y brillo especular; crea `Texture2D` no legible en CPU + `Sprite.Create`. | Aloca textura GPU (una sola vez por sprite). | Llamado por getters `Disc` y `Card`. |

- **Lógica crítica (`GaltonTheme.cs`, L39–46 — Contraste WCAG de etiquetas):**
```csharp
public static Color TextColorFor(Color background, float spriteMultiplier = 0.87f)
{
    float r = SrgbToLinear(Mathf.Clamp01(background.r * spriteMultiplier));
    float g = SrgbToLinear(Mathf.Clamp01(background.g * spriteMultiplier));
    float b = SrgbToLinear(Mathf.Clamp01(background.b * spriteMultiplier));
    float luminance = 0.2126f * r + 0.7152f * g + 0.0722f * b;
    return luminance > 0.175f ? Background : Ink;
}
```

---

### `GamblingPanel.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/GamblingPanel.cs`](../Assets/Scripts/UI/GamblingPanel.cs) — `public class GamblingPanel : MonoBehaviour` (191 líneas).
- **Responsabilidad:** Controlar el panel modal de ruleta invocado por `GamblerBallBehaviour`, serializando apuestas concurrentes, permitiendo giro manual o salto rápido (*click to skip*), ponderando sectores según `Luck` y entregando el factor multiplicador al aterrizaje.
- **Variables y configuración clave:**
  - Singleton: `public static GamblingPanel Instance { get; private set; }`.
  - `[SerializeField]` (`Mayne.unity` en `Gambling Presenter`): `root`, `wheel` (`RectTransform`), `resultLabel`, `spinButton`, `spinDuration` (`2.2f` en C#, `2.5` en escena), `resultDuration` (`0.85f` en C#, `0.8` en escena).
  - Estado interno: `owner` (`BallBase`), `waitingForClick`, `spinning`, `skipRequested`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L23–28): Fija `Instance = this`, enlaza `spinButton` a `BeginSpin`, oculta `root`.
  - `Update()` (L30–41): *Watchdog defensivo*: si `owner == null && root.activeSelf` (p. ej. bola destruida al reiniciar run), limpia estado y oculta el panel.
  - `OnDestroy()` (L186–190): Desuscribe `spinButton` y limpia `Instance`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public IEnumerator Spin(BallBase ball, Action<double> done)` | Espera `while (owner != null)`, muestra panel debajo del árbol de habilidades, espera clic del usuario, sortea sector (`RollWeightedSector`), anima 4 vueltas + ángulo del sector con ease-out cúbico en `unscaledDeltaTime` tocando ticks cada 36°, muestra resultado/celebración, espera `resultDuration` real y llama `done(factor)`. | Bloquea corrutina de `BallController`, reproduce SFX/VFX, rota ruleta. | Llamado por `GamblerBallBehaviour.ResolveLanding`. |
| `private int RollWeightedSector()` | Si `luck <= 0`, elección uniforme `0..9`; si no, asigna peso `1 + 1.5*luck` a `x10` y `1 + 1.0*luck` a `x5` frente a `1` en el resto. | Ninguno. | Llamado por `Spin`. |
| `private void BeginSpin()` | Bloqueado si `SkillTreeController.IsAnyOpen` o `owner == null`; en primer clic inicia giro, en segundo solicita *skip*. | Avanza fase de la ruleta. | Listener de `spinButton`. |
| `private void PlaceBelowSkillTree()` | Coloca `root` al frente y justo por debajo de `SkillTreeController.Instance.Window` si comparten padre. | Cambia orden jerárquico (`SetSiblingIndex`). | Llamado por `Spin`. |

- **Lógica crítica (`GamblingPanel.cs`, L139–159 — Ruleta ponderada por `Luck`):**
```csharp
private int RollWeightedSector()
{
    float luck = GameManager.Instance != null ? GameManager.Instance.GetLuck(owner != null ? owner.Definition : null) : 0f;
    if (luck <= 0f) return UnityEngine.Random.Range(0, RouletteWheel.Multipliers.Length);

    float total = 0f;
    float[] weights = new float[RouletteWheel.Multipliers.Length];
    for (int i = 0; i < RouletteWheel.Multipliers.Length; i++) {
        int mult = RouletteWheel.Multipliers[i];
        weights[i] = mult >= 5 ? 1f + luck * (mult >= 10 ? 1.5f : 1.0f) : 1f;
        total += weights[i];
    }
    float roll = UnityEngine.Random.value * total;
    for (int i = 0; i < weights.Length; i++) {
        roll -= weights[i];
        if (roll <= 0f) return i;
    }
    return weights.Length - 1;
}
```

---

### `GamePresentation.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/GamePresentation.cs`](../Assets/Scripts/UI/GamePresentation.cs) — `[DefaultExecutionOrder(200)] public class GamePresentation : MonoBehaviour` (760 líneas).
- **Responsabilidad:** Mediador principal de la interfaz de usuario: arranca y enlaza todos los controladores UI, adjunta `SaveSystem`, coordina exclusividad de ventanas, controla `Time.timeScale`, gestiona la ventana de Prestigio y atajos de teclado/ratón, construye botones Save/Reset en Settings y anima micro-interacciones en `unscaledDeltaTime`.
- **Variables y configuración clave:**
  - Singleton: `public static GamePresentation Instance { get; private set; }`.
  - `[SerializeField]` (35+ campos todos cableados en `Mayne.unity`): `game`, `spawner`, `tree`, `workshop`, `progression`, `batchConfiguration`, `optionsUI`, `menu`, `settings`, `batchContent`, `cards` (`[5]`), botones HUD/Menú/Settings, `prestigeWindow` y sus arrays `[4]` de botones/títulos/etiquetas.
  - Estado interno: `initialized`, `played`, `settingsFromMenu`, `returnToWorkshop`, `returnToHud`, delegados cacheados, `listeners` (lista de pares `(Button, UnityAction)`), timers de animación (`prestigeCardAnimTimer`, `prestigeSurgeTimer`, `moneyPunchTimer`, `saveFlashTimer`, `resetConfirmTimer`), `saveSystem` y botones clonados (`saveGameButton`, `resetSaveButton`, `saveStatusText`).
- **Ciclo de vida de Unity:**
  - `Awake()` (L66): Fija `Instance = this`.
  - `Start()` (L68–138): Inicializa `tree`, `workshop`, `progression`, `batchConfiguration`, `optionsUI`, 5 `BallBatchCard`; enlaza todos los botones con `Bind(...)`; suscribe eventos de `game`/`spawner`; adjunta/inicializa `SaveSystem`; construye controles de guardado (`BuildSaveMenuControls`); ejecuta `saveSystem.TryLoad()`; llama `Refresh()` y `ShowMainMenu()`.
  - `Update()` (L468–516): Ejecuta `UpdateSaveMenuTimers()` y `UpdateAnimations()`; comprueba si el foco actual está en un `InputField`; procesa clic derecho (toggle Skill Tree), teclas `1..4` (`RequestLaunch`) y `Escape` (cierra modales por prioridad o abre Settings — *omitiendo `workshop.IsOpen`*).
  - `OnDestroy()` (L589–607): Desuscribe eventos, limpia todos los `listeners`, resetea `Instance` y restaura `Time.timeScale = 1`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `private void OpenHudGoals()` / `OpenHudLandings()` | Si no hay modales bloqueantes, fija `returnToHud = true` y abre Goals/Stats en `progression`. | Pausa y abre vista de datos. | Listeners HUD. |
| `private void OpenPrestige()` | Cierra ventanas, muestra `prestigeWindow`, pausa (`timeScale = 0`), inicia animación escalonada de botones y llama `RefreshPrestige()`. | Pausa y abre Ascensión. | Listener de `prestigeButton`. |
| `private void ClosePrestige()` | Oculta `prestigeWindow` y vuelve a `OpenSettings(settingsFromMenu)`. | Retorna a Settings. | Listener de `prestigeCloseButton` / Escape. |
| `private void DoPrestige()` | Llama `game.TryPrestige()`; si triunfa, reproduce SFX/VFX, inicia surge del texto resumen y refresca Prestige/HUD. | Reinicia run con bonos permanentes. | Listener de `prestigeAscendButton`. |
| `private void OnMoneyChanged()` | Si la subida supera `max(25, 15%)`, inicia `moneyPunchTimer`; actualiza `lastMoneyObserved` y `RefreshPrestige()`. | Anima texto de dinero. | Suscrito a `game.MoneyChanged`. |
| `private void BuyPrestigeUpgrade(int index)` | Llama `game.TryBuyPrestigeUpgrade(index)`; si triunfa, llama `RefreshPrestige()` y `Refresh()`. | Compra mejora permanente. | Listeners de `prestigeUpgradeButtons[0..3]`. |
| `private void RefreshPrestige()` | Formatea rango, multiplicador, shards/cores, umbral siguiente, hitos y estado de las 4 mejoras permanentes (`Midas Resonance`, `Chrono Overdrive`, `Cosmic Architect`, `Starlight Fortune`). | Actualiza TMP y colores. | Llamado por `OpenPrestige`, `DoPrestige`, `OnMoneyChanged`, `BuyPrestigeUpgrade`, carga. |
| `private static string FormatActiveMilestones(int count)` / `FormatNextMilestone(int count)` | Mapean `PrestigeCount` a descripción textual de hitos conseguidos y próximo objetivo. | Ninguno. | Llamado por `RefreshPrestige`. |
| `private void Bind(Button button, UnityAction action)` | Añade `action` a `button.onClick` de forma segura y la registra en `listeners`. | Registra listener para limpieza. | Llamado por `Start`, `BuildSaveMenuControls`. |
| `private void OpenSkills()` | Si no hay modales bloqueantes abiertos, llama `CloseWindows()` y `tree.Open()`. | Abre árbol de habilidades. | Listener `skillsButton`, clic derecho en `Update`. |
| `private void OpenWorkshop()` | Llama `CloseWindows()` y `workshop.Open()`. | Abre Pin Workshop. | Listener `pinButton`. |
| `private void Refresh()` | Activa `pinButton` según `WorkshopUnlocked`, `hudGoalsButton` según existencia de metas, muestra tarjetas desbloqueadas apiladas y ajusta altura de `batchContent`. | Actualiza visibilidad y layout del HUD. | Llamado por `Start`, `ProgressChanged`, `DoPrestige`, carga. |
| `public bool SelectPin(Pin pin)` | Retorna `initialized && workshop.Select(pin)`. | Selecciona/equipa pin. | Llamado por `Pin.OnPointerClick`. |
| `private void OpenOptions()` / `public void CloseOptions()` | Abre/cierra `optionsUI` gestionando `settings` y `timeScale = 0`. | Cambia modal activo. | `optionsButton`, `optionsUI.BackRequested`, Escape. |
| `public void RequestLaunch(int batchIndex)` | Si `initialized`, llama `spawner.TryLaunch(batchIndex)`. | Lanza tanda manual. | `BallBatchCard.Launch`, `Update` (`1..4`). |
| `public void OpenBatchConfiguration(GameObject root)` | Verifica ausencia de modales bloqueantes, cierra otras ventanas y activa `root` al frente. | Abre configuración de tandas. | Llamado por `BatchConfigurationUI.Open`. |
| `public void OpenGacha()` | Verifica `WorkshopUnlocked`, fija `returnToWorkshop = true` y llama `progression.OpenGacha()`. | Abre cápsulas desde Workshop. | Llamado por `PinWorkshopUI.OpenGacha`. |
| `public void ShowDataWindow(GameObject root)` / `public void CloseDataWindow()` | Gestionan ventanas de `ProgressionUI` preservando flags de retorno (`Workshop`, `HUD` o `Settings`) y `Time.timeScale`. | Alterna modales y pausa. | Llamado por `ProgressionUI`, Escape. |
| `public void OpenSettings(bool fromMenu)` / `private void CloseSettings()` | Muestran u ocultan `settings` manteniendo `timeScale = 0` mientras esté abierto o en menú. | Pausa o reanuda simulación. | Escape, botones de menú/HUD. |
| `private void CloseWindows()` | Cierra `batchConfiguration`, `tree`, `workshop`, `progression`, `prestigeWindow`, `optionsUI`. | Cierra modales secundarios. | Llamado por métodos `Open*`. |
| `public void ShowMainMenu()` / `private void Play()` | Muestran el menú principal (`timeScale = 0`) o reanudan la partida (`timeScale = 1`). | Cambia estado juego/menú. | `Start`, `mainMenuButton`, `playButton`. |
| `private void BatchCompleted(double value)` | Reproduce `fx.PlaySlot(spawnPos, Accent, value)` al completar tanda con premio positivo. | VFX resumen sobre spawn. | Suscrito a `spawner.BatchCompleted`. |
| `private void UpdateAnimations()` | Anima en `unscaledTime` pulso del botón Prestigio, entrada de cartas, surge de resumen y *punch* del saldo de dinero. | Modifica escalas y colores UI. | Llamado por `Update`. |
| `private void BuildSaveMenuControls()` | Reajusta anclas Y en `settings`, clona `optionsButton` para crear `SaveGameButton` y `ResetSaveButton`, y crea `SaveStatusText`. | Instancia controles de guardado en runtime. | Llamado por `Start`. |
| `private Button CloneSettingsButton(...)` / `SetVerticalAnchors(...)` | Clona botón, sustituye `ButtonClickedEvent` para borrar listeners copiados y reconfigura anclas/texto. | `Instantiate` UI. | Llamado por `BuildSaveMenuControls`. |
| `private void OnSaveGameClicked()` / `OnResetSaveClicked()` / `UpdateSaveMenuTimers()` | Ejecutan guardado manual con flash `"Saved!"` (`1.5s`) y reset total en 2 clics (`"Confirm?"` durante `4s`). | Guarda o borra JSON en disco. | Listeners de botones clonados y `Update`. |
| `private void RefreshAllAfterLoad()` / `UpdateSaveStatusUI()` / `UpdatePlayButtonLabel()` | Sincronizan Workshop, histograma, HUD, Prestigio y etiquetas `"Autosave ON · ..."` / `"RESUME"` / `"Continue"` / `"Play"`. | Refresca toda la UI tras carga/reset. | Llamado por `Start`, `OnResetSaveClicked`, `SaveStateChanged`. |

---

### `OptionsUI.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/OptionsUI.cs`](../Assets/Scripts/UI/OptionsUI.cs) — `public class OptionsUI : MonoBehaviour` (319 líneas).
- **Responsabilidad:** Ventana de opciones de accesibilidad (`ReducedMotion` persistido en `PlayerPrefs`), volumen SFX/Música y controles de carpeta/reproducción para `MusicFolderPlayer`.
- **Variables y configuración clave:**
  - Constante: `ReducedMotionKey = "BB_ReducedMotion"`.
  - `[SerializeField]`: `root`, 11 botones (`backButton`, `motionButton`, `testSfxButton`, `applyFolderButton`, `browseFolderButton`, `openFolderButton`, `reloadMusicButton`, `prevTrackButton`, `playPauseButton`, `nextTrackButton`, `shuffleButton`), 6 etiquetas TMP, 2 `Slider`, `folderInput` (`TMP_InputField`), `soundManager`, `musicPlayer`.
  - Propiedad/Evento: `IsOpen`, `public event Action BackRequested;`.
  - Estado interno: `buttonBindings`, `initialized`, `subscribed`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L47–50): Restaura `GaltonEffects.ReducedMotion` desde `PlayerPrefs` al arrancar.
  - `OnDestroy()` (L306–318): Desuscribe `musicPlayer.StateChanged`, elimina listeners de los 11 botones y de ambos sliders.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Initialize()` | Idempotente; resuelve fallbacks (`SoundManager.Instance`, `FindFirstObjectByType<MusicFolderPlayer>()`), enlaza 11 botones y 2 sliders con `SetValueWithoutNotify`, suscribe `StateChanged` y cierra `root`. | Configura UI de opciones. | Llamado por `GamePresentation.Start`, `Open`. |
| `public void Open()` / `public void Close()` | Inicializa si hace falta, muestra `root` encima, sincroniza ruta y refresca controles (o desactiva `root`). | Abre/cierra opciones. | Llamado por `GamePresentation`, `OnBackClicked`. |
| `private void Bind(Button button, UnityAction callback)` | Registra `onClick` en `buttonBindings`. | Registra listener. | Llamado por `Initialize`. |
| `private void OnBackClicked()` | Invoca `BackRequested` o `GamePresentation.Instance.CloseOptions()` o `Close()`. | Vuelve a Settings. | Listener de `backButton`. |
| `private void ToggleMotion()` | Invierte `GaltonEffects.ReducedMotion`, guarda en `PlayerPrefs` (`Save()`) y refresca texto. | Escribe `PlayerPrefs`. | Listener de `motionButton`. |
| `private void TestSfx()` | Llama `SoundManager.PlaySkillBuy()`. | Emite sonido de prueba. | Listener de `testSfxButton`. |
| `private void ApplyFolder()` / `BrowseFolder()` / `OpenFolder()` / `ReloadMusic()` | Gestionan carpeta de música (`EditorUtility.OpenFolderPanel` solo en `#if UNITY_EDITOR`; `OpenFolderInExplorer()` en builds). | Cambia/abre carpeta o recarga pistas. | Listeners de carpeta. |
| `private void PrevTrack()` / `TogglePlayPause()` / `NextTrack()` / `ToggleShuffle()` | Delegan directamente en `musicPlayer` con comprobación nula. | Controlan reproducción musical. | Listeners de transporte. |
| `private void OnSfxVolumeChanged(float value)` / `OnMusicVolumeChanged(float value)` | Actualizan `soundManager.SfxVolume` / `musicPlayer.MusicVolume` (o guardan en `PlayerPrefs` si faltan) y refrescan etiquetas de porcentaje. | Cambia volumen y guarda en `PlayerPrefs`. | Listeners de `sfxSlider` / `musicSlider`. |
| `private void SyncFolderInput()` / `RefreshAll()` / `RefreshMotionLabel()` / `RefreshVolumeLabels()` / `RefreshMusicState()` | Sincronizan campo de texto, `"MOTION: LOW/HIGH"`, porcentajes y estado de pista/botones (`TrackCount > 0`). | Actualiza TMPs y botones. | Llamado por `Open`, eventos y acciones. |

---

## Módulo 8: UI (`Assets/Scripts/UI/`) — Parte 2 de 2

### `PinWorkshopUI.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/PinWorkshopUI.cs`](../Assets/Scripts/UI/PinWorkshopUI.cs) — `public class PinWorkshopUI : MonoBehaviour` (564 líneas). Tipos anidados: `public enum UpgradeMode { SmartFive, SinglePin, WholeRow, MaxBoard }`, `[Serializable] public sealed class ModuleRow`, `private sealed class HoldRepeater : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler`.
- **Responsabilidad:** Panel del Taller de Pines para seleccionar pines, equipar/quitar los 16 modificadores desde `PinModuleInventory`, ajustar su probabilidad izquierda/derecha (`PinTuning`), mejorar pines en 4 modos (incluyendo pulsación continua `HoldRepeater`) y gastar `BallPlans` en mejoras de módulo.
- **Variables y configuración clave:**
  - `[SerializeField]`: `game`, `presentation`, `inventory`, `root`, `detail`, `leftText`, `rightText`, `upgradeText`, `emptyText`, `modeLabel`, `left`, `right`, `upgrade`, `closeButton`, `gachaButton` (`[FormerlySerializedAs("capsulesButton")]`), `removeButton`, `cancelButton`, `modeButton`, `moduleRows` (`10` en escena + clonados hasta `16`), `plansText`, `upgradeModuleButton`, `upgradeModuleText`.
  - Propiedad: `public bool IsOpen => root != null && root.activeSelf;`.
  - Estado interno: `selected`, `armed`, `placing`, `initialized`, `mode` (`SmartFive`), `upgradeHold`, referencias suscritas y `listenerButtons`/`listenerCallbacks`.
- **Ciclo de vida de Unity:**
  - `HoldRepeater` (`OnPointerDown`, `OnPointerUp`, `OnPointerExit`, `OnDisable`, `Update`): Espera `0.28s` tras clic izquierdo mantenido y repite `onRepeat?.Invoke()` cada `0.09s` en `unscaledDeltaTime`.
  - `PinWorkshopUI.OnDestroy()` (L546–563): Desuscribe 5 eventos (`inventory.Changed`, `BallPlans.Changed`, `game.MoneyChanged`, `game.ProgressChanged`, `board.Changed`), limpia listeners de botones y llama `Close()`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool Initialize()` | Idempotente; valida referencias (`HasValidReferences`), clona filas faltantes (`PopulateMissingModuleRows`), enlaza botones, adjunta `HoldRepeater` a `upgrade` y suscribe los 5 eventos. | Prepara Workshop y listeners. | Llamado por `GamePresentation.Start`, `Open`. |
| `private void PopulateMissingModuleRows()` | Clona la última fila de `moduleRows` para cualquier modificador de `Settings.modifiers` ausente en la escena (`11..16`). | `Instantiate` de filas UI. | Llamado por `Initialize`. |
| `private void CycleUpgradeMode()` | Rota `mode` entre `SmartFive`, `SinglePin`, `WholeRow`, `MaxBoard` y llama `RefreshDetail()`. | Cambia modo de mejora. | Listener de `modeButton`. |
| `private bool HasValidReferences()` | Verifica referencias no nulas y ausencia de duplicados en botones/textos/filas iniciales. | Ninguno. | Llamado por `Initialize`. |
| `private void CacheListener(int index, Button button, UnityAction callback)` | Almacena par botón/callback para limpieza en `OnDestroy`. | Ninguno. | Llamado por `Initialize`. |
| `private bool GateWorkshop()` | `initialized && game != null && inventory != null && game.WorkshopUnlocked`. | Ninguno. | Interno. |
| `public void Open()` / `public void Close()` | Abre al frente si `GateWorkshop()`; al cerrar deselecciona pin (`SetSelected(false)`, `OnPointerExit(null)`), cancela colocación y oculta `root`. | Muestra/oculta taller. | Llamado por `GamePresentation`, `Refresh`. |
| `public void CancelPlacement()` | Limpia `placing = false`, `armed = null` y refresca detalle. | Cancela modo colocación. | Listener `cancelButton`, `Close`, `Select`. |
| `private void Arm(PinModifierDefinition modifier)` / `ArmRemoval()` | Activa `placing = true` con módulo o `null` (quitar) y llama `RefreshDetail()`. | Entra en modo colocación. | Listeners de `moduleRows` y `removeButton`. |
| `private void OpenGacha()` | Llama `presentation.OpenGacha()`. | Navega a cápsulas. | Listener de `gachaButton`. |
| `public bool Select(Pin pin)` | Alterna selección visual de `pin`; si `placing`, intenta `inventory.Equip(pin, modifier)` y reproduce `SoundManager.PlayPinUpgrade()`; refresca UI. | Selecciona o equipa pin. | Llamado por `GamePresentation.SelectPin`. |
| `private void ExecuteUpgrade()` | Ejecuta compra según `UpgradeMode`: `SinglePin`, bucle x5 `SmartFive`, `WholeRow` o `MaxBoard`, y llama `Refresh()`. | Gasta dinero y mejora pines. | Listener `upgrade` y `HoldRepeater`. |
| `private PinModifierDefinition ResolveUpgradeModuleTarget()` | Retorna `selected.Modifier` si es poseído; si no, el módulo poseído con menor coste en `BallPlans`. | Ninguno. | Llamado por `UpgradeSelectedModule`, `RefreshDetail`. |
| `private void UpgradeSelectedModule()` | Llama `inventory.TryUpgradeModule(ResolveUpgradeModuleTarget())`, reproduce `SoundManager.PlaySkillBuy()` y refresca. | Gasta `BallPlans` y sube nivel. | Listener de `upgradeModuleButton`. |
| `private void TuneLeft()` / `TuneRight()` / `Tune(int direction)` | Llama `selected.TryTune(±1)` y refresca. | Gasta dinero y sesga pin. | Listeners de `left` y `right`. |
| `public void Refresh()` | Si `!GateWorkshop()` cierra; si no, llama `RefreshInventory` y `RefreshDetail`, actualiza botones de acción y `gachaButton`. *(Se ejecuta incluso si `!IsOpen`).* | Refresca toda la UI del taller. | Eventos, `Initialize`, `Open`, acciones. |
| `private void RefreshInventory(bool unlocked)` | Filtra módulos poseídos, reposiciona filas visibles cada `74px` y formatea nombre/nivel/`- EQUIPPED`. | Actualiza scroll de módulos. | Llamado por `Refresh`. |
| `private void RefreshDetail()` | Actualiza detalle del pin, botones Left/Right, modo/coste de mejora de pines, saldo `"PLANS: X"` y botón de mejora de módulo. | Asigna TMPs y colores. | Llamado por `Refresh`, `CycleUpgradeMode`, `CancelPlacement`, `Arm*`. |
| `private string Cost(int step)` | Formatea `TuningCost(step)` como `"MAX"` o `"$" + Format`. | Ninguno. | Llamado por `RefreshDetail`. |

---

### `ProgressionUI.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/ProgressionUI.cs`](../Assets/Scripts/UI/ProgressionUI.cs) — `public class ProgressionUI : MonoBehaviour` (643 líneas). Subtipos: `GoalRow`, `BoxRow`, `ButtonCallback`.
- **Responsabilidad:** Controlar tres ventanas modales de datos: **Goals** (37 metas), **Landings** (`DistributionChart` + estadísticas) y **Gacha** (6 cápsulas con overlay animado de apertura y revelación).
- **Variables y configuración clave:**
  - `[SerializeField]`: `game`, `presentation`, `spawner`, `goals`, `stats`, `gacha` (`[FormerlySerializedAs("capsules")]`), `tickets`, `prize`, `statistics`, `chart` (`DistributionChart`), `gachaScroll`, `closeButtons`, `rows` (`21` en escena + clonadas hasta `37`), `boxes` (`3` en escena + clonadas hasta `6`), y 10 campos del `Capsule Reveal Overlay` (`revealOverlay`, `revealCardRect`, `revealGlowRect`, `revealCardImage`, `revealGlowImage`, `revealEmblemImage`, `revealTitle`, `revealDesc`, `revealHint`, `revealDismissButton`).
  - Propiedad: `public bool IsOpen => goals.activeSelf || gacha.activeSelf || stats.activeSelf;`.
  - Estado interno: `buttonCallbacks`, `teaserTitles`, `oddsBuffer` (`8`), `teaserRng`, `initialized`, `subscribed`, `animatingOpen`, `dismissReveal`, delegados cacheados.
- **Ciclo de vida de Unity:** `OnDestroy()` (L610–642): Desuscribe 7 eventos (`Progression.Changed`, `Collection.Changed`, `Game.ProgressChanged`, `Game.MoneyChanged`, `Spawner.BallLanded`, `Board.Changed` x2) y limpia `buttonCallbacks`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public bool Initialize()` | Idempotente; clona filas faltantes (`EnsureGoalRows`, `EnsureBoxRows`), enlaza botones Claim/Open/Close/Dismiss y suscribe los 7 callbacks; llama `BoardChanged()` y `CloseAll()`. | Prepara los 3 paneles y sus listeners. | Llamado por `GamePresentation.Start`. |
| `private IEnumerator AnimateCapsuleOpening(GachaDefinition box, RewardDefinition reward)` | Corrutina multi-fase (0.78s carga/reel de títulos con jitter + 0.24s ruptura + post-pulso + 0.30s rebote elástico + espera hasta 2.2s o clic en `revealDismissButton`; versión reducida si `ReducedMotion`). | Bloquea cierres (`animatingOpen`), reproduce SFX/VFX y muestra overlay. | Iniciado por botón Open de `BoxRow`. |
| `private IEnumerator AnimateGoalClaim(Button claimButton)` | Corrutina 0.22s que anima escala (`+18%`) y flash dorado del botón al reclamar meta. | Anima botón reclamado. | Iniciado por botón Claim de `GoalRow`. |
| `private static string DescribeRewardEffect(RewardDefinition reward)` | Switch sobre los 10 `CollectionRewardEffect` para describir el premio en el overlay. | Ninguno. | Llamado por `AnimateCapsuleOpening`. |
| `private void EnsureGoalRows()` / `EnsureBoxRows()` | Clonan el último elemento template de `rows`/`boxes` para cubrir todas las entradas de `Settings.challenges` (`122px` paso) y `Settings.gachas` (`252px` paso). | `Instantiate` filas UI faltantes. | Llamado por `Initialize`. |
| `private void Bind(Button button, UnityAction callback)` | Registra `onClick` en `buttonCallbacks`. | Registra listener. | Llamado por `Initialize`. |
| `public void OpenGoals()` / `OpenStats()` / `OpenGacha()` | Abren ventana vía `presentation.ShowDataWindow(...)` y refrescan; `OpenGacha` además fuerza reconstrucción de `ScrollRect` y `RectMask2D.PerformClipping()`. | Muestra ventana modal y pausa juego. | Llamado por `GamePresentation`. |
| `public void CloseAll()` | Pone `animatingOpen = false` y desactiva `revealOverlay`, `goals`, `gacha`, `stats`. | Cierra paneles (sin `StopAllCoroutines`). | Llamado por `Initialize`, `GamePresentation`. |
| `public void RecordLanding(int column)` | Delega en `chart?.AddResult(column)`. | Actualiza histograma. | Suscrito a `spawner.BallLanded`. |
| `public void BoardChanged()` | Delega en `chart?.SetBoard(subscribedBoard)`. | Actualiza columnas de histograma. | Suscrito a `board.Changed`, `GamePresentation`. |
| `private void Refresh()` | Sale si `!IsOpen`; actualiza los 37 `GoalRow`, contador `tickets`, las 6 `BoxRow` con probabilidades en `oddsBuffer` y estadísticas de `statistics`. | Actualiza UI cuando algún panel está abierto. | Llamado por eventos y acciones. |
| `private static string FormatChallengeProgress(ChallengeDefinition goal, double value)` | Formatea `%` (`EdgeRatio`), `$` (`Earned`/`BatchValue`) o `GaltonNumbers.Format`. | Ninguno. | Llamado por `Refresh`. |

---

### `RouletteWheel.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/RouletteWheel.cs`](../Assets/Scripts/UI/RouletteWheel.cs) — `public class RouletteWheel : MaskableGraphic` (105 líneas).
- **Responsabilidad:** Dibujar proceduralmente la ruleta arcade de 10 sectores (`0, 1, 5, 0, 1, 10, 1, 0, 5, 1`) con borde de cobre, bisel oscuro, radios metálicos y cubo central.
- **Variables y configuración clave:** `public static readonly int[] Multipliers = { 0, 1, 5, 0, 1, 10, 1, 0, 5, 1 };`.
- **Ciclo de vida / Callbacks:** `protected override void OnPopulateMesh(VertexHelper mesh)` (L20–72): Genera ~1.348 vértices (684 triángulos) con borde `1.05R`, bisel `1.01R`, 10 sectores × 12 pasos con sombreado radial, 10 radios de semiancho `1.6f`, anillo interior y disco central.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static Color SectorColor(int multiplier)` | Devuelve color por premio: `0` carmesí, `1` pizarra, `5` cobre, `10` dorado. | Ninguno. | Llamado por `OnPopulateMesh`. |
| `private static void AddRing(VertexHelper mesh, Vector2 center, float rIn, float rOut, Color color, int steps)` | Emite `steps` quads cerrados entre dos radios. | Construye anillos de malla. | Llamado por `OnPopulateMesh`. |
| `private static void AddDisc(VertexHelper mesh, Vector2 center, float radius, Color color, int steps)` | Emite `steps` triángulos desde el centro. | Construye disco central. | Llamado por `OnPopulateMesh`. |

---

### `SkillNodeUI.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/SkillNodeUI.cs`](../Assets/Scripts/UI/SkillNodeUI.cs) — `public class SkillNodeUI : MonoBehaviour, IPointerClickHandler` (211 líneas).
- **Responsabilidad:** Vista individual de cada uno de los 107 nodos en el árbol de habilidades: estado visual (completado/comprable/bloqueado), LOD semántico según zoom, doble clic para comprar y flash/escala de celebración al adquirir.
- **Variables y configuración clave:**
  - `[SerializeField]`: `skill` (`SkillDefinition`), `button`, `background`, `icon`, `statusText`, `nameText`, `symbolText`.
  - Constante: `CelebrationDuration = 0.38f`.
  - Propiedades: `Skill`, `Rect`, `HasSceneReferences` (usada por `GaltonSceneBuilder`).
  - Estado interno: `owner`, `motion` (`UIButtonMotion`), `motionChecked`, `iconLayoutCached`, `iconBaseAnchoredPos`, `iconBaseScale`, `restingBgColor`, `restingScale`, `celebrationTimer`.
- **Ciclo de vida de Unity:**
  - `OnDestroy()` (L39–42): Quita `Select` de `button.onClick`.
  - `OnPointerClick(PointerEventData)` (L50–57): En clic izquierdo válido sin arrastre, llama `owner.Select(skill)` y en `clickCount % 2 == 0` llama `owner.Buy(skill)`.
  - `Update()` (L180–207): Anima flash dorado y escala pop durante `celebrationTimer` (`0.38s` o `0.14s` en `ReducedMotion`).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Bind(SkillTreeController controller)` | Guarda `owner` y re-enlaza `button.onClick` a `Select`. | Evita listeners duplicados. | Llamado por `SkillTreeController.Initialize`. |
| `private void Select()` | Invoca `owner.Select(skill)`. | Selecciona nodo. | Listener de `button`. |
| `public void Refresh(SkillTreeController controller, bool selected)` | Activa/oculta nodo según visibilidad; actualiza textos, paleta (`Gold`/`Emerald`/`Danger`), icono/sigla de rama y `restingScale` (`1.07` si seleccionado) en `UIButtonMotion`. | Actualiza estado visual del nodo. | Llamado por `SkillTreeController.Refresh`. |
| `public void ApplyZoomLOD(float zoom)` | En zoom `< 0.62` hasta `0.42`, atenúa alfa de textos hasta `0` y amplía/centra el icono hasta `1.38x`. | Adapta legibilidad según zoom. | Llamado por `SkillTreeController.OnZoomChanged`. |
| `public void PlayPurchaseCelebration()` | Activa `celebrationTimer` (o tintado suave `0.14s` bajo `ReducedMotion`). | Inicia animación en `Update`. | Llamado por `SkillTreeController.BuySelected`. |
| `private static Color BranchColor(SkillDefinition skill)` | Delega en `GaltonTheme.BranchColor(skill)`. | Ninguno. | Llamado por `Refresh`. |

---

### `SkillTreeLines.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/SkillTreeLines.cs`](../Assets/Scripts/UI/SkillTreeLines.cs) — `[RequireComponent(typeof(CanvasRenderer))] public class SkillTreeLines : MaskableGraphic` (227 líneas).
- **Responsabilidad:** Dibujar las conexiones Bézier cúbicas entre nodos activos del árbol y sus prerrequisitos, con halo exterior, chevrón direccional, compensación por zoom y paquetes luminosos animados en enlaces completados o disponibles.
- **Variables y configuración clave:** `[SerializeField] private float thickness = 4.5f;`, `nodes`, `tree`, `nodeLookup`, `hasAnimatedFlow`, `lastReducedMotion`, `currentZoom`.
- **Ciclo de vida / Callbacks:**
  - `LateUpdate()` (L41–53): Si `tree.IsOpen` y (`ReducedMotion` cambió o `!reduced && hasAnimatedFlow`), llama `SetVerticesDirty()` cada frame.
  - `OnPopulateMesh(VertexHelper mesh)` (L55–119): Calcula grosor inverso al zoom (`Clamp(currentZoom, 0.34, 1)`), 10 o 18 segmentos por curva, dibuja halo (`2.5x`), trazo central, paquete animado (`t = Repeat(...)`) y chevrón en `t = 0.72`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void SetZoom(float zoom)` | Si varió `> 0.002f`, actualiza `currentZoom` y marca `SetVerticesDirty()` si el árbol está abierto. | Marca rebuild de malla. | Llamado por `SkillTreeController.OnZoomChanged`. |
| `public void SetNodes(SkillNodeUI[] views, SkillTreeController controller = null)` | Construye `nodeLookup` indexado por `SkillDefinition` y marca `SetVerticesDirty()`. | Indexa nodos y redibuja. | Llamado por `SkillTreeController.Initialize`. |
| `private Color ConnectionColor(SkillDefinition skill, out bool isActiveFlow)` | `Gold (true)` si completo, `EmeraldGlow (true)` si comprable, `Danger (false)` si cumple reqs, `Line` al 72% alfa en otro caso. | Ninguno. | Llamado por `OnPopulateMesh`. |
| `private static Vector2 EvaluateBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)` | Polinomio cúbico de Bernstein en `t`. | Ninguno. | Llamado por `OnPopulateMesh`, `DrawPulsePacket`, `DrawBezierRibbon`. |
| `private static void DrawPulsePacket(...)` | Emite un cometa de 5 vértices / 3 triángulos desplazándose por la curva. | Añade geometría al `VertexHelper`. | Llamado por `OnPopulateMesh`. |
| `private static void DrawBezierRibbon(...)` | Extrude banda continua por tangentes finitas a lo largo de `segments`. | Añade geometría al `VertexHelper`. | Llamado por `OnPopulateMesh`. |
| `private static void DrawChevron(...)` | Emite un triángulo direccional en el enlace. | Añade geometría al `VertexHelper`. | Llamado por `OnPopulateMesh`. |
| `private static void AddVertex(VertexHelper mesh, Vector2 position, Color tint)` | Añade `UIVertex.simpleVert`. | Emite vértice. | Helpers geométricos. |

---

### `UIButtonMotion.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/UIButtonMotion.cs`](../Assets/Scripts/UI/UIButtonMotion.cs) — `public class UIButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler` (129 líneas).
- **Responsabilidad:** Micro-animación por resorte subamortiguado (`k = 420`, `c = 26`, `ζ ≈ 0.634`) al pasar el ratón, pulsar y soltar en 224 botones de la escena, reproduciendo sonido de clic y respetando `ReducedMotion`.
- **Variables y configuración clave:** `target`, `current`, `restingScale`, `velocity`, `hovered`, `settled`, `wasReducedMotion`, `initial`, `cachedButton`, `IsInteractive`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L18–23): Captura `initial = transform.localScale` y cachea `Button`.
  - `Update()` (L41–79): Integra el resorte en `unscaledDeltaTime` (máx `0.05s`) hasta converger (`settled`), o fija `initial * restingScale` en `ReducedMotion`.
  - `OnPointerEnter` / `Exit` / `Down` / `Up` (L81–118): Ajustan `target` (`1.042` hover, `0.935` pulsado) e impulsos `velocity`; `OnPointerDown` dispara `SoundManager.PlayButtonClick()`.
  - `OnDisable()` (L120–128): Restaura estado y `initial * restingScale`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void SetRestingScale(float multiplier)` | Acota `restingScale` a `[0.85, 1.25]` y despierta la integración (o ajusta escala inmediata si `ReducedMotion`). | Modifica escala objetivo base. | Llamado por `SkillNodeUI.Refresh`. |

---

### `UIDragArea.cs`
- **Archivo y clase:** [`Assets/Scripts/UI/UIDragArea.cs`](../Assets/Scripts/UI/UIDragArea.cs) — `public class UIDragArea : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler` (260 líneas).
- **Responsabilidad:** Controlar el paneo por arrastre con inercia exponencial independiente de FPS y el zoom con rueda del ratón anclado bajo el cursor dentro del árbol de habilidades.
- **Variables y configuración clave:** `[SerializeField]`: `target`, `viewport`, `graphSizeMultiplier`; propiedad `CurrentZoom`; evento `public event Action<float> ZoomChanged;`; estado interno (`MinZoom = 0.22f`, `MaxZoom = 2f`, `fixedSize`, `corners[4]`, `velocity`, `targetZoom`, `lastNotifiedZoom`, `dragging`, `resetPending`).
- **Ciclo de vida de Unity:**
  - `OnEnable()` / `OnDisable()` (L57–68): Sincronizan `targetZoom`, notifican zoom al habilitar y frenan arrastre/inercia al deshabilitar.
  - `LateUpdate()` (L70–94): Reencuadra si cambió tamaño del viewport; suaviza `zoom` (`Exp(-14*dt)`), integra desplazamiento inercial `v * (1 - e^-8dt) / 8` y llama `ClampPosition()`.
  - `OnInitializePotentialDrag`, `OnBeginDrag`, `OnDrag`, `OnEndDrag`, `OnScroll` (L130–191): Manejan arrastre izquierdo (`eligibleForClick = false`), EMA de velocidad (`Exp(-20*dt)`) y escala multiplicativa (`Exp(scrollDelta.y * 0.12)`).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void Configure(RectTransform graph, RectTransform view, Vector2 size, float min, float max)` | Establece referencias, límites de zoom y llama `ResetView()`. | Configura área arrastrable. | Llamado por `SkillTreeController.Initialize`. |
| `public void Focus(Vector2 point, float zoom)` | Centra el punto normalizado `point` en `viewport.rect.center` al nivel `zoom`, acota y notifica. | Enfoca vista inicial en nodo raíz. | Llamado por `SkillTreeController.Open`. |
| `public void ResetView()` | Redimensiona `target` a `fixedSize`, calcula zoom de ajuste mínimo y centra el contenido (o marca `resetPending` si el viewport aún mide 0). | Encuadra todo el grafo. | Llamado por `Configure`, `Focus`, `LateUpdate`, `SkillTreeController.Fit`. |
| `private void ApplyZoom(float zoom)` | Mide punto mundial bajo `zoomPointer`, aplica escala y compensa la traslación para mantener el punto inmóvil bajo el ratón; acota y notifica. | Escala y desplaza `target`. | Llamado por `LateUpdate`, `ResetView`. |
| `private void NotifyZoomChanged(bool force = false)` | Dispara `ZoomChanged` si `force` o delta `> 0.0005f`. | Notifica a `SkillTreeController`. | Llamado por `OnEnable`, `Focus`, `ResetView`, `ApplyZoom`. |
| `private Bounds ContentBounds()` | Obtiene las 4 esquinas mundiales de `target` y las convierte al espacio de `viewport`. | Ninguno (reutiliza `corners[4]`). | Llamado por `ResetView`, `ClampPosition`. |
| `private void MoveInViewport(Vector3 offset)` | Aplica desplazamiento local de viewport transformado al mundo de `target`. | Desplaza `target.position`. | Llamado por `Focus`, `ResetView`, `ClampPosition`. |
| `private static float AxisCorrection(float min, float max, float viewMin, float viewMax)` | Calcula corrección continua para cubrir el viewport si el contenido es mayor, o quedar dentro si es menor. | Ninguno. | Llamado por `ClampPosition`. |
| `private void ClampPosition()` | Aplica `AxisCorrection` en X/Y y anula la componente de `velocity` si choca con un borde. | Limita pan y rebote en bordes. | Llamado por `LateUpdate`, `OnDrag`, `Focus`, `ResetView`, `ApplyZoom`. |

- **Lógica crítica (`UIDragArea.cs`, L78–93 — Integración exponencial de zoom e inercia):**
```csharp
if (viewport != null && !Mathf.Approximately(target.localScale.x, targetZoom)) {
    float zoom = Mathf.Lerp(target.localScale.x, targetZoom, 1f - Mathf.Exp(-14f * dt));
    if (Mathf.Abs(zoom - targetZoom) < 0.0001f) zoom = targetZoom;
    ApplyZoom(zoom);
}
if (!dragging && velocity.sqrMagnitude > 0.01f) {
    // Integración exacta de v(t) = v0 * e^(-8t): distancia independiente de FPS.
    float decay = Mathf.Exp(-8f * dt);
    target.anchoredPosition += velocity * ((1f - decay) / 8f);
    velocity *= decay;
}
```

---

## Módulo 9: Audio (`Assets/Scripts/Audio/`)

### `MusicFolderPlayer.cs`
- **Archivo y clase:** [`Assets/Scripts/Audio/MusicFolderPlayer.cs`](../Assets/Scripts/Audio/MusicFolderPlayer.cs) — `public class MusicFolderPlayer : MonoBehaviour` (427 líneas).
- **Responsabilidad:** Escanear recursivamente una carpeta local en busca de archivos `.mp3`, `.ogg` y `.wav`, decodificarlos asíncronamente vía `UnityWebRequestMultimedia` y ofrecer controles de reproducción, historial de 64 pistas, shuffle sin repetición inmediata y persistencia en `PlayerPrefs`.
- **Variables y configuración clave:**
  - Constantes `PlayerPrefs`: `MusicVolumePrefKey = "BB_MusicVolume"`, `MusicFolderKey`, `MusicShuffleKey`.
  - `[SerializeField]`: `musicSource` (`AudioSource` en `SoundManager`).
  - Propiedades/Evento: `IsPaused`, `TrackCount`, `CurrentTrackIndex`, `CurrentTrackName`, `StatusText`, `MusicVolume`, `MusicFolder`, `Shuffle`, `public event Action StateChanged;`.
  - Estado interno: `tracks`, `playHistory` (tope 64), `musicVolume` (`0.55f`), `musicFolder`, `shuffle`, `isLoading`, `currentTrackIndex`, `loadToken`, `consecutiveFailures`, `currentClip`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L69–84): Fallback `GetComponent<AudioSource>()`, desactiva `playOnAwake`/`loop`, restaura volumen/shuffle/carpeta desde `PlayerPrefs`.
  - `Start()` (L86–89): Llama `ReloadFolder()`.
  - `Update()` (L91–99): Si no está pausado ni cargando y `!musicSource.isPlaying`, llama `AdvanceAfterTrackEnd()`.
  - `OnDestroy()` (L422–426): Incrementa `loadToken` y destruye `currentClip` (`StopAndDestroyClip`).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public void SetFolder(string path)` | Guarda ruta (o por defecto), persiste en `PlayerPrefs` (`Save()`) y recarga carpeta. | E/S de disco y recarga de pistas. | Llamado por `OptionsUI`. |
| `public void ReloadFolder()` | Cancela cargas (`loadToken++`), destruye clip previo, crea carpeta por defecto si falta, escanea `*.*` (`AllDirectories`) filtrando `.mp3`/`.ogg`/`.wav`, ordena case-insensitive e inicia pista `0` o aleatoria. | Bloqueo síncrono de listado + inicio de corrutina. | Llamado por `Start`, `SetFolder`, `TogglePlayPause`, `OptionsUI`. |
| `public void TogglePlayPause()` | Alterna pausa (`Pause()` / `UnPause()` / `Play()`), o inicia carga si faltaba el clip o la lista. | Controla reproducción y emite `StateChanged`. | Llamado por `OptionsUI`. |
| `public void NextTrack()` / `PreviousTrack()` | Avanzan al siguiente índice (`PickNextIndex`) o retroceden sacando de `playHistory` (o módulo si vacío); en 1 pista reinician `time = 0`. | Cambia pista activa. | Llamado por `OptionsUI`. |
| `public void ToggleShuffle()` | Invierte propiedad `Shuffle` (que persiste en `PlayerPrefs` y emite `StateChanged`). | Activa/desactiva aleatorio. | Llamado por `OptionsUI`. |
| `public void OpenFolderInExplorer()` | Abre `new Uri(target).AbsoluteUri` con `Application.OpenURL(...)`. | Abre explorador de archivos del SO. | Llamado por `OptionsUI`. |
| `private void AdvanceAfterTrackEnd()` | Repite si hay 1 pista; si hay varias, llama `StartLoadingTrack(PickNextIndex(), true)`. | Pasa a la siguiente canción. | Llamado por `Update`. |
| `private int PickNextIndex()` | Secuencial `(idx + 1) % n` o aleatorio excluyendo `currentTrackIndex`. | Ninguno. | Llamado por `NextTrack`, `AdvanceAfterTrackEnd`. |
| `private void StartLoadingTrack(int index, bool recordHistory)` | Guarda índice previo en `playHistory` (max 64) e inicia `LoadAndPlayRoutine(index, ++loadToken)`. | Lanza corrutina de carga web/archivo. | Llamado por `ReloadFolder`, `NextTrack`, `PreviousTrack`, `TogglePlayPause`, `AdvanceAfterTrackEnd`. |
| `private IEnumerator LoadAndPlayRoutine(int index, int token)` | Solicita `UnityWebRequestMultimedia.GetAudioClip` con `Uri`; comprueba `token == loadToken`; en fallo de red intenta siguiente pista si no agotó `tracks.Count`; destruye clip previo, asigna y reproduce el nuevo. | Carga y decodifica audio en RAM; emite `StateChanged`. | Iniciado por `StartLoadingTrack`. |
| `private void StopAndDestroyClip()` | Detiene `musicSource`, limpia `.clip` y llama `Destroy(currentClip)`. | Libera memoria de `AudioClip`. | Llamado por `ReloadFolder`, `LoadAndPlayRoutine`, `OnDestroy`. |
| `private static AudioType GetAudioType(string filePath)` | `.mp3 -> MPEG`, `.ogg -> OGGVORBIS`, `.wav -> WAV`, si no `UNKNOWN`. | Ninguno. | Llamado por `ReloadFolder`, `LoadAndPlayRoutine`. |
| `private static string GetDefaultFolder()` | `<Proyecto>/Music` en `#if UNITY_EDITOR`; `persistentDataPath/Music` en builds. | Ninguno. | Llamado por `Awake`, `SetFolder`, `OpenFolderInExplorer`. |

---

### `SoundManager.cs`
- **Archivo y clase:** [`Assets/Scripts/Audio/SoundManager.cs`](../Assets/Scripts/Audio/SoundManager.cs) — `public class SoundManager : MonoBehaviour` (493 líneas).
- **Responsabilidad:** Reproducir efectos de sonido con posibilidad de clips manuales en Inspector y respaldo completo de síntesis PCM procedural en tiempo real (44.1 kHz mono normalizada) con limitación de frecuencia (*throttling*).
- **Variables y configuración clave:**
  - Constantes: `SfxVolumePrefKey = "BB_SfxVolume"`, `SampleRate = 44100`, `PinHitCooldown = 0.035f`, `SlotLandCooldown = 0.045f`, `RouletteTickCooldown = 0.015f`.
  - Tabla pentatónica G mayor: `PentatonicFreqs = { 392.00f, 440.00f, 493.88f, 587.33f, 659.25f, 783.99f }`.
  - Singleton: `public static SoundManager Instance { get; private set; }`.
  - `[SerializeField]`: `sfxSource` + 16 `AudioClip` opcionales (**todos `null` en `Mayne.unity`**).
  - Propiedad: `SfxVolume` (`PlayerPrefs` + `Save()`). Cachés internos de clips generados (`pinNormalClips[6]`, `pinModifierClips[6]`, `pinHeavyClips[6]` y 17 `gen*`).
- **Ciclo de vida de Unity:**
  - `Awake()` (L79–91): Singleton (`Destroy(this)` si duplicado), obtiene `sfxSource` y restaura `SfxVolume` (`0.8f` por defecto).
  - `OnDestroy()` (L481–492): Destruye todos los `AudioClip` en `generatedClips`, limpia los arrays de caché y resetea `Instance`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static void PlayPinHit(int row, bool hasModifier, bool heavy)` → `PlayPinHitInternal(...)` | Throttle `35ms`; sintetiza o reutiliza clip por fila mod 6 (`PentatonicFreqs`) según peso/modificador. | `PlayOneShot` en `sfxSource`. | Llamado por `BallController.Traverse`. |
| `public static void PlaySlotLand(double multiplier, bool bigWin)` → `PlaySlotLandInternal(...)` | Throttle `45ms`; fanfarria C mayor (`>=5x` o borde) o chime D5→A5. | `PlayOneShot`. | Llamado por `BallController.Traverse`. |
| `public static void PlayBatchLaunch(bool isAuto)` → `PlayBatchLaunchInternal(...)` | Barrido ascendente corto (`210→440 Hz` auto o `190→560 Hz` manual). | `PlayOneShot`. | Llamado por `BallSpawner`. |
| `public static void PlayButtonClick()` | Chirp descendente 25ms (`920→440 Hz`). | `PlayOneShot`. | Llamado por `UIButtonMotion`, `GamePresentation`. |
| `public static void PlaySkillBuy()` | Chime ascendente E5→B5 (`0.22s`). | `PlayOneShot`. | Llamado por `SkillTreeController`, `ProgressionUI`, `PinWorkshopUI`, `OptionsUI`. |
| `public static void PlayPinUpgrade()` | Ping metálico A5 con sobretonos `2.0x` y `2.76x` (`0.19s`). | `PlayOneShot`. | Llamado por `Pin`, `PinWorkshopUI`. |
| `public static void PlayCapsuleOpen()` | Barrido ascendente cuadrático `240→840 Hz` con trémolo 18 Hz (`0.45s`). | `PlayOneShot`. | Llamado por `ProgressionUI`. |
| `public static void PlayCapsuleReveal()` | Arpegio de 4 notas C mayor (`0.48s`). | `PlayOneShot`. | Llamado por `ProgressionUI`. |
| `public static void PlayRouletteTick()` | Throttle `15ms`; tick descendente 20ms (`1250→520 Hz`). | `PlayOneShot`. | Llamado por `GamblingPanel`. |
| `public static void PlayRouletteResult(int factor)` → `PlayRouletteResultInternal(...)` | Descendente si `<=0` (bust), 5 notas si `>=5` (jackpot) o 2 notas si `1` (safe). | `PlayOneShot`. | Llamado por `GamblingPanel`. |
| `public static void PlayEffectTrigger(int effectType)` → `PlayEffectTriggerInternal(...)` | Sintetiza acorde/barrido específico para `Dupliball` (`0`), `BouncyRage` (`1`) y `Overclock` (`2`). | `PlayOneShot`. | Llamado por `BallSpawner`. |
| `public static void PlayPrestige()` | Arpegio amplio C5–E5–G5–C6 (`0.68s`). | `PlayOneShot`. | Llamado por `GamePresentation`. |
| `private void PlayClip(AudioClip clip, float gain)` | Comprueba `sfxVolume > 0.001f`, aplica volumen y llama `sfxSource.PlayOneShot`. | Emite audio. | Usado por todos los `Play*`. |
| `private AudioClip GetOrCreate(ref AudioClip cache, string clipName, float duration, Func<float, float> sampleFunc, float peakGain)` | Si `cache == null`, muestrea `duration * 44100` frames, normaliza al pico deseado, crea `AudioClip.Create(..., mono)` y guarda en `generatedClips`. | Aloca array `float[]` y crea `AudioClip` nativo una vez por sonido. | Usado por todos los sintetizadores. |
| `private static float Note(float t, float start, float freq, float length, float decay, float harmonicWeight)` | Onda senoidal fundamental + 2º armónico multiplicada por envolvente `Env`. | Ninguno. | Usado por `GetOrCreate` lambdas. |
| `private static float Env(float t, float attack, float decay, float duration)` | Ataque lineal + decaimiento exponencial + fade-out final de 4ms. | Ninguno. | Usado por `Note` y barridos. |
| `private static float SmoothWindow(float t, float fadeIn, float fadeOut, float duration)` | Ventana trapezoidal de entrada y salida suave. | Ninguno. | Usado por `PlayCapsuleOpen`, `PlayBatchLaunchInternal`, `PlayEffectTriggerInternal`. |

---

## Módulo 10: Visuals (`Assets/Scripts/Visuals/`)

### `BallVisualEffects.cs`
- **Archivo y clase:** [`Assets/Scripts/Visuals/BallVisualEffects.cs`](../Assets/Scripts/Visuals/BallVisualEffects.cs) — `[RequireComponent(typeof(SpriteRenderer))] public class BallVisualEffects : MonoBehaviour` (195 líneas).
- **Responsabilidad:** Gestionar el halo HDR hijo, el rastro `TrailRenderer` cónico, el pulso visual de rebote y un presupuesto global de hasta `24` luces `Light2D` simultáneas para bolas activas.
- **Variables y configuración clave:**
  - `[SerializeField]` (en `Ball.prefab`): `lightIntensity` (`0.25f`), `lightRadius` (`1.9f` en C#, `1` en prefab), `haloScale` (`1.2f`), `haloOpacity` (`0.35f`), `trailDuration` (`0.14f`), `trailWidth` (`0.12f`).
  - Estáticos: `MaxActiveLights = 24`, `BounceDuration = 0.18f`, `activeLights`, `sharedWidthCurve`, `sharedUnlitMaterial`, `TrailAlphaKeys`.
  - Estado interno: `ownsLight`, `motionWasReduced`, `stats`, `glowLight`, `body`, `halo`, `trail`, `trailFade` (`Gradient`), `trailColorKeys` (`[3]`), `currentColor`, `currentIntensity`, `valueProgress`, `baseTrailWidth`, `bounceRemaining`.
- **Ciclo de vida de Unity:**
  - `Awake()` (L56–85): Asigna `GaltonTheme.Disc`, crea hijo `"Ball outline"` con `GaltonTheme.Glow` unlit, crea y configura `TrailRenderer`, suscribe `stats.VisualChanged += UpdateVisuals` e inicializa colores.
  - `OnEnable()` / `OnDisable()` / `OnDestroy()` (L87–105): Adquieren/liberan luz del cupo global, habilitan/limpian `trail` y desuscriben `VisualChanged`.
  - `Update()` (L164–172): Decae `bounceRemaining` (`Time.unscaledDeltaTime`) y aplica `ApplyPulse(BouncePulse())`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `private static AnimationCurve TaperCurve` *(propiedad)* | Inicializa curva compartida de ancho de estela `(0,1) -> (0.42,0.55) -> (1,0)`. | Ninguno. | Llamado por `Awake`. |
| `private static Material UnlitSpriteMaterial(Material bodyMaterial)` | Reutiliza `"Sprites/Default"` si coincide o instancia un material compartido. | Aloca `Material` estático una vez. | Llamado por `Awake`. |
| `private void TryAcquireLight()` | Si `activeLights < 24`, añade/activa `Light2D` (Point) e incrementa `activeLights`. | Añade `Light2D` al objeto. | Llamado por `OnEnable`, `PlayBounce`. |
| `private void ReleaseLight()` | Si poseía luz, la desactiva y decrementa `activeLights`. | Libera cupo de luz URP 2D. | Llamado por `OnDisable`, `OnDestroy`. |
| `private void UpdateVisuals(Color ballColor, Color trailColor, double visualValue)` | Calcula `valueProgress` logarítmico, escala intensidad/ancho/duración y reconstruye `trailFade` con punta HDR sin alocar `Gradient`. | Actualiza luz, halo y trail. | Suscrito a `BallBase.VisualChanged`, `Awake`. |
| `public void PlayBounce()` | Intenta adquirir luz y activa `bounceRemaining = 0.18f` (o `0` en `ReducedMotion`). | Inicia pulso visual de rebote. | Llamado por `BallController.Traverse`. |
| `private float BouncePulse()` | Decaimiento cuadrático `(bounceRemaining / 0.18f)^2`. | Ninguno. | Llamado por `Update`. |
| `private void ApplyPulse(float pulse)` | Modula intensidad de `glowLight`, escala/HDR del halo hijo, ancho del trail y blancura del cuerpo. | Mutación visual del rebote. | Llamado por `Update`, `OnDisable`, `UpdateVisuals`, `PlayBounce`. |

---

### `GaltonColors.cs`
- **Archivo y clase:** [`Assets/Scripts/Visuals/GaltonColors.cs`](../Assets/Scripts/Visuals/GaltonColors.cs) — `public class GaltonColors : ScriptableObject` (136 líneas, sin `[CreateAssetMenu]`).
- **Responsabilidad:** Paleta de gradientes (`Assets/GaltonColors.asset`) que traduce nivel de pin, valor de bola (ciclos logarítmicos), ciclos acumulados del trail y multiplicadores de slot (16 colores base + progresión áurea HSV para potencias `>= 2^16`) en colores de alto contraste.
- **Variables y configuración clave:** `[SerializeField]`: `pinLevelAtWhite` (`30`), `pinColors`, `ballCycleValue` (`1e6` en C#, `170000000` en `.asset`), `ballColors`, `trailStepsToEnd` (`4`), `trailColors`; tabla constante `SlotTierPalette[16]`.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public Color ForPin(int level)` | Mapea `level / pinLevelAtWhite` en `pinColors` y pasa por `VisiblePinColor`. | Ninguno. | Llamado por `Pin.CurrentColor`. |
| `public Color ForBall(double value)` | Calcula módulo `% ballCycleValue` y mapea logarítmicamente `Log10(x+1)/Log10(cycle+1)` en `ballColors`. | Ninguno. | Llamado por `BallBase.UpdateVisualValue`. |
| `public Color ForTrail(double value)` | Cuenta ciclos completos `Floor(value / ballCycleValue)` y los mapea linealmente en `trailColors`. | Ninguno. | Llamado por `BallBase.UpdateVisualValue`. |
| `private static Color SlotTierColor(int tier)` | Usa `SlotTierPalette[0..15]`, o ángulo áureo HSV (`0.52 + (tier-15) * 0.381966`) para `tier >= 16`. | Ninguno. | Llamado por `ResolveSlotColor`. |
| `public Color ForSlot(double multiplier)` / `ResolveSlotColor(double multiplier)` / `FallbackColor(double multiplier)` | Calcula `Log2(max(1, multiplier))` e interpola entre tiers enteros consecutivos. | Ninguno. | Llamado por `SlotView`, `Pin`, `DistributionChart`, `BallController`. |
| `public static Color VisiblePinColor(Color color)` | Garantiza saturación `>= 0.42`, valor `>= 0.88` en HSV y mezcla `16%` blanco. | Ninguno. | Llamado por `ForPin`, `Pin`. |
| `private static Gradient DefaultRgbGradient()` / `DefaultBallGradient()` / `DefaultTrailGradient()` | Constructores de gradientes por defecto del asset. | Asigna `Gradient` solo como valor inicial. | Inicialización de campos. |

---

### `GaltonEffects.cs`
- **Archivo y clase:** [`Assets/Scripts/Visuals/GaltonEffects.cs`](../Assets/Scripts/Visuals/GaltonEffects.cs) — `public class GaltonEffects : MonoBehaviour` (762 líneas). Subtipos: `LabelState`, `FlashState`, `RingState`.
- **Responsabilidad:** Motor central de VFX del tablero con pools fijos sin alocaciones en runtime (`32` textos TMP, `10` flashes `Light2D`, `12` ondas expansivas), `ParticleSystem` con presupuesto por frame (`280` total, `150` pines, `900` global), modulación de `Volume` URP y camera shake en callbacks de renderizado, todo controlado por `ReducedMotion`.
- **Variables y configuración clave:**
  - Estático: `public static bool ReducedMotion { get; set; }`.
  - `[SerializeField]` (`Mayne.unity` en `GaltonBoard`): `pinSparks` (`3`), `textDuration` (`0.65f`), `textRise` (`0.38f`), `floatingFont`, `slotSparks` (`9`), `slotFlashIntensity` (`0.95f`), `slotFlashDuration` (`0.34f`), `floatingLabels` (`128` pre-creados en escena, pool cap `LabelLimit = 32`), `maxShakeDistance` (`0.045f`).
  - Constantes: `FrameParticleLimit = 280`, `PinParticleLimit = 150`, `FlashLimit = 10`, `RingLimit = 12`, `LabelLimit = 32`.
- **Ciclo de vida y Render Callbacks:**
  - `Awake()` (L80–179): Inicializa hasta 32 `floatingLabels`, pre-crea pools de `10` `Light2D` y `12` `SpriteRenderer` (rings), instancia `ParticleSystem` `"Galton Sparks"` con material aditivo `"Universal Render Pipeline/Particles/Unlit"` y llama `CachePostVolume()`.
  - `OnEnable()` / `OnDisable()` / `OnDestroy()` (L195–237): Registran/desregistran `RenderPipelineManager.beginCameraRendering`/`endCameraRendering` y `Camera.onPreCull`/`onPostRender`, restauran cámara/volumen, vacían pools y destruyen `sparkMaterial`.
  - `Update()` (L624–673): Restaura cámara defensivamente, decae `trauma` (`3.8/s`), ejecuta `UpdateVolumeBoost(dt)` y actualiza todos los `LabelState`, `FlashState` y `RingState` activos.
- **Catálogo completo de métodos (36 métodos incluyendo callbacks):**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `private void CachePostVolume()` | Busca `FindFirstObjectByType<Volume>()` y cachea `Bloom`, `ChromaticAberration`, `LensDistortion`, `Vignette` base. | Lee perfil de volumen URP. | Llamado por `Awake`, `TriggerPostPulse`. |
| `public void TriggerPostPulse(float strength = 0.7f)` | Si `!ReducedMotion`, eleva `postPulse` hasta `Clamp01(strength)`. | Dispara pulso post-proceso en `Update`. | Llamado por `ProgressionUI`, `GamePresentation`, interno. |
| `public void PlayPin(Vector3 position, Color color, double bonus, BallDefinition ballType = null, int contactIndex = 0)` | Emite chispas de pin, llama `PlayBallPinSignature`, flash throttled (`35ms`), texto `"+bonus"` throttled (`40ms`) y añade shake/post-pulso si `HasHeavyLanding`. | Partículas, luz, texto y shake. | Llamado por `BallController.Traverse`. |
| `private void PlayBallPinSignature(Vector3 position, BallDefinition ballType, int contactIndex, float intensity)` | Invoca `custom.PlayPinHitEffect(...)` y callout `"TRAIT xN"` en rebotes múltiples; o 4 chispas en `BallRule.Alternating`. | Partículas y callout. | Llamado por `PlayPin`. |
| `public void PlayPulseWave(Vector3 position, Color color)` | Emite anillo de 14 chispas, onda expansiva, flash `1.1`, pulso URP `0.25` y texto `"PULSE!"`. | VFX completo de Pulse. | Llamado por `BallController.Traverse`. |
| `public void PlayChemicalReaction(Vector3 fromPin, Vector3 toBall, double bonus)` | Anillo esmeralda en el pin + onda, 8 chispas, flash y `"CHEM +X"` en la bola objetivo. | VFX de reacción química. | Llamado por `ChemicalBallBehaviour`. |
| `public void EmitFlightTrailSpark(Vector3 position, Color color)` | Throttle `22ms`; reserva 1 partícula no-payout y emite chispa ascendente. | Partícula única en vuelo. | Llamado por `BallController.MoveTo`. |
| `public void PlayCelebration(Vector3 position, Color color, float intensityScale = 0.85f, float postPulseStrength = 0.55f)` | Burst, anillo, pilar vertical, shockwave, flash prioritario, shake y pulso URP configurables sin texto numérico. | VFX de celebración UI/habilidad/ruleta. | Llamado por `ProgressionUI`, `GamePresentation`, `SkillTreeController`, `GamblingPanel`. |
| `public void PlaySlot(Vector3 position, Color color, double reward, BallDefinition ballType = null)` | Calcula tier logarítmico (`Log10(reward+1)/5`); emite burst, anillo, shockwave, pilar opcional, efecto especial `PlayLandingEffect`, extra `"JACKPOT!"` si Golden/x5+, confetti si tamaño `>=1.15`, texto `"+$X"`, flash y shake. | VFX completo de premio en slot. | Llamado por `BallController.Traverse`, `GamePresentation.BatchCompleted`. |
| `private void SpawnShockwave(Vector3 position, Color color, float startScale, float endScale, float duration)` | Activa primer anillo libre o recicla el más antiguo (omitido en `ReducedMotion`). | Usa pool `RingState[12]`. | Llamado por `PlayPulseWave`, `PlayChemicalReaction`, `PlayCelebration`, `PlaySlot`. |
| `private void EmitVerticalPillar(Vector3 position, Color color, int requested, float speed)` | Emite partículas verticales ascendentes con presupuesto `payout = true`. | Emite `ParticleSystem`. | Llamado por `PlayCelebration`, `PlaySlot`. |
| `private static Color HdrBoost(Color c, float boost)` | Multiplica RGB por `boost` (o `1` en `ReducedMotion`). | Ninguno. | Helpers de partículas. |
| `public void EmitBehaviorBurst(Vector3 position, Color color, int count, float speedMin, float speedMax, float sizeMin, float sizeMax)` | Emite ráfaga radial HDR `1.55x` (presupuesto no-payout). | Emite `ParticleSystem`. | Llamado por los `BallBehaviour`. |
| `public void SpawnSpecialCallout(Vector3 position, string text, Color color)` / `TrySpawnCallout(...)` | Emite etiqueta de texto especial con throttle de `80ms`. | Usa pool `LabelState`. | Llamado por `ConstructorBallBehaviour`, interno. |
| `private int TakeParticles(int requested, bool payout)` | Reinicia contadores por `Time.frameCount` y recorta cantidad según límites de frame (`280`), pines (`150`) y `ParticleLimit`. | Control de presupuesto. | Usado por todos los emisores. |
| `private void EmitBurst(...)` / `EmitRisingParticles(...)` *(código muerto)* / `EmitConfetti(...)` / `EmitRing(...)` | Constructores de emisión directa `sparks.Emit(EmitParams, 1)` para ráfagas, confetti arcoíris y anillos circulares. | Emisión de partículas GPU/CPU. | Usado por `Play*` y `Emit*`. |
| `private void SpawnText(string value, Vector3 position, Color color, float size, bool payout)` | Selecciona slot de `LabelState` libre (o expulsa texto no-payout más antiguo si `payout`); configura escala y deriva horizontal. | Usa pool de textos TMP. | Llamado por `PlayPin`, `PlaySlot`, `PlayPulseWave`, `PlayChemicalReaction`, `TrySpawnCallout`. |
| `private void PlayFlash(Vector3 position, Color color, float strength, bool priority, float duration)` | Selecciona ranura de `FlashState[10]` (expulsa no-prioritarios primero) y activa `Light2D` (reducida al 35% / tope 0.45 en `ReducedMotion`). | Usa pool `Light2D`. | Llamado por `PlayPin`, `PlayChemicalReaction`, `PlayCelebration`, `PlaySlot`. |
| `private void UpdateVolumeBoost(float dt)` / `ResetVolumeBoost()` | Decae `postPulse` (`3.4/s`) y modula `Bloom (+0.52)`, `Chromatic (+0.24)`, `Lens (-0.06)`, `Vignette (+0.07)` cuadráticamente, restaurando base al acabar. | Modifica overrides de URP `Volume`. | Llamado por `Update`, `OnDisable`, `OnDestroy`. |
| `private void AddShake(float amount)` | Eleva `trauma = Max(trauma, Min(0.68f, amount * 0.65f))` salvo `ReducedMotion`. | Acumula trauma de cámara. | Llamado por `PlayPin`, `PlayCelebration`, `PlaySlot`. |
| `BeginCameraRendering` / `EndCameraRendering` / `BeginBuiltinCamera` / `EndBuiltinCamera` / `ApplyCameraShake` / `RestoreCamera` | Inyectan desplazamiento Lissajous (`unscaledTime * 21f`) y tilt Z en `Camera.main` antes del render y restauran posición/rotación exactas al concluir. | Mueve y restaura cámara en el mismo frame de render. | Suscrito a `RenderPipelineManager` y `Camera`. |

---

## Módulo 11: Editor (`Assets/Editor/`)

Todos los scripts de este módulo se compilan exclusivamente en `Assembly-CSharp-Editor`.

### `BallDefinitionInspector.cs`
- **Archivo y clase:** [`Assets/Editor/BallDefinitionInspector.cs`](../Assets/Editor/BallDefinitionInspector.cs) — `[CustomEditor(typeof(BallDefinition))] public class BallDefinitionInspector : Editor` (22 líneas).
- **Responsabilidad:** Renderizar un inspector anidado en línea para el `BallBehaviour` referenciado dentro de un `BallDefinition` sin salir del asset de bola.
- **Variables y configuración clave:** `private Editor behaviorEditor;`.
- **Callbacks de Editor:** `OnInspectorGUI()`, `OnDisable()` (destruye `behaviorEditor` con `DestroyImmediate`).
- **Catálogo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public override void OnInspectorGUI()` | Dibuja `DrawDefaultInspector()`; si `ball.CustomBehavior != null`, dibuja cabecera `"Custom behavior"`, cachea editor con `CreateCachedEditor` y llama `behaviorEditor.OnInspectorGUI()`. | Permite editar el `.asset` de comportamiento compartido desde `BallDefinition`. | Invocado por el Inspector de Unity. |
| `private void OnDisable()` | Si `behaviorEditor != null`, ejecuta `DestroyImmediate(behaviorEditor)`. | Libera editor cacheado. | Invocado por Unity al cerrar/cambiar selección. |

---

### `GaltonAssetDeletion.cs`
- **Archivo y clase:** [`Assets/Editor/GaltonAssetDeletion.cs`](../Assets/Editor/GaltonAssetDeletion.cs) — `public static class GaltonAssetDeletion` (156 líneas). *(No implementa `AssetModificationProcessor`, solo se ejecuta desde `GaltonEditorWindow`.)*
- **Responsabilidad:** Borrado seguro de ScriptableObjects (`SkillDefinition`, `BallDefinition`, `BatchEffectDefinition`, `PinModifierDefinition`, `ChallengeDefinition`, `GachaDefinition`, `RewardDefinition`), validando dependencias en escenas/prefabs, destruyendo o limpiando vistas en escena (`Undo`), limpiando arrays/referencias rotas en `.asset` y enviando el asset (y prefab hermano si aplica) a la papelera del SO.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static bool Delete(Object target)` | Valida estado de edición y ruta en `Assets/`; bloquea si escenas no cargadas o prefabs dependen del asset; solicita confirmación; limpia filas/nodos UI en escenas abiertas (`Undo.DestroyObjectImmediate`); purga referencias en todos los `.asset` y `MonoBehaviour`s cargados (`ClearReferences`); guarda assets y mueve el archivo (y prefab generado coincidente) a la papelera con `MoveAssetToTrash`. | Destruye objetos de escena, reescribe `.asset` en disco, marca escenas dirty, elimina archivos al Trash. | Llamado por `GaltonEditorWindow.DeleteSelected`. |
| `private static void RemoveRows(SerializedObject data, string field, string reference, Object target, HashSet<GameObject> views)` | Recorre arrays serializados (`choices`, `effectChoices`, `moduleRows`, `rows`, `boxes`) hacia atrás buscando `reference == target`; programa destrucción si los hermanos son hijos del botón, si no desactiva `GameObject` con `Undo`, y elimina elemento del array. | Modifica arrays UI y agenda destrucción de filas. | Llamado por `Delete`. |
| `private static void RemoveArrayElement(SerializedProperty array, int index)` | Llama `DeleteArrayElementAtIndex` hasta dos veces si el tamaño no decreció (patrón estándar de `ObjectReference` en Unity). | Limpia hueco nulo en array serializado. | Llamado por `RemoveRows`, `ClearReferences`. |
| `private static void ClearReferences(Object owner, Object target)` | Recorre propiedades serializadas de `owner`; elimina elementos en arrays homogéneos cuyo elemento `0` sea `ObjectReference` y pone a `null` campos escalares coincidentes; aplica y marca dirty. | Limpia referencias huérfanas en `.asset` y componentes. | Llamado por `Delete`. |

---

### `GaltonEditorWindow.cs`
- **Archivo y clase:** [`Assets/Editor/GaltonEditorWindow.cs`](../Assets/Editor/GaltonEditorWindow.cs) — `public class GaltonEditorWindow : EditorWindow` (1.319 líneas). Clases privadas anidadas: `Catalog`, `Node`.
- **Responsabilidad:** Ventana integral de autoría accesible en `Tools/Bouncy Bally/Editor` con 10 pestañas (`Settings`, `Balls`, `Skills`, `Tree`, `Pins`, `Effects`, `Goals`, `Gachas`, `Rewards`, `Scene`), gestión de catálogos e IDs únicos, editor visual de grafo del árbol de habilidades (pan, zoom, snap a rejilla, detección de ciclos, creación de hijos) y edición directa de los 7 managers clave en escena.
- **Variables y configuración clave:** `SettingsPath`, listas `Tabs` (10), `BranchFilters` (5), `SnapLabels`/`SnapSteps`, `SceneTypes` (7), `Catalogs` (7 mapeos tipo→campo de `BouncyBallySettings`), estado serializado de ventana (`tab`, `selected`, `graphScroll`, `zoom`, `snapIndex`, filtros) y cachés de assets/nodos/inspectores/buffers de dibujo.
- **Callbacks de Editor:** `OnEnable()` (suscribe `Undo.undoRedoPerformed`, `projectChanged`, `hierarchyChanged`), `OnDisable()` (desuscribe eventos, destruye `sceneInspector`), `OnGUI()` (bloquea en Play/Compilación, barra global, pestañas, banner de `GaltonScriptTemplates` pendiente y panel activo).
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static void Open()` | Abre/enfoca la ventana (`minSize` `960x600`) desde `[MenuItem("Tools/Bouncy Bally/Editor")]`. | Abre EditorWindow. | Menú de Unity. |
| `private void OnEnable()` / `OnDisable()` | Configuran título/tamaño mínimo, eventos del editor y limpieza de caches/arrastre. | Suscripción/limpieza de eventos. | Ciclo de `EditorWindow`. |
| `private void Refresh()` | Limpia cachés de assets, títulos, invalidez de ID y marca `nodesDirty = true`; recarga `settings`. | Fuerza refresco de GUI. | `OnEnable`, `Undo`, `projectChanged`, acciones. |
| `private Object[] FindAssets(Type type)` | Cachea `AssetDatabase.FindAssets` en `Assets` ordenado por ruta. | Lectura en `AssetDatabase`. | `DrawAssets`, `BuildTabLabels`, `SyncCatalogs`. |
| `private static Catalog TabCatalog(int index)` | Mapea índices de pestaña `1,2,4,5,6,7,8` al `Catalog` correspondiente. | Ninguno. | `OnGUI`, `BuildTabLabels`. |
| `private string[] BuildTabLabels()` | Añade conteo de elementos a cada pestaña. | Asigna array de strings. | `OnGUI`. |
| `private void OnGUI()` | Dibuja barra superior (`Sync catalogs`, `Sync scene`, `Save assets`), selector de pestañas, banner `HasPending` y contenido de la pestaña. | Control principal de UI del editor. | Unity IMGUI. |
| `private static string Singular(string text)` | Singulariza nombres de pestañas (`Goals`→`Goal`, etc.). | Ninguno. | `DrawAssets`. |
| `private void DrawSettings()` | Muestra inspector de `BouncyBallySettings.asset` o botón para crearlo. | Edita settings. | `OnGUI` (tab 0). |
| `private void DrawAssets(Catalog catalog)` | Barra Create/Duplicate/Delete, lista filtrable por rama/texto y panel derecho con cabecera, inspector serializado y botón opcional de script. | Crea/duplica/borra/edita SOs. | `OnGUI` (tabs de catálogo). |
| `private static bool MatchesBranchFilter(SkillDefinition skill, int filterIndex)` | Filtra skills en `All`, `Main`, `Auto Batch`, `Effects`, `Balls`. | Ninguno. | `DrawAssets`, `MatchesTreeFilter`. |
| `private void DeleteSelected()` | Termina arrastre/pan, invoca `GaltonAssetDeletion.Delete(selected)`, limpia selección y refresca. | Borrado seguro de asset. | `DrawAssets`, `DrawTree`. |
| `private string AssetTitle(Object asset)` | Cachea campo `"title"` serializado (o `skill.Title`, fallback `asset.name`). | Lee `SerializedObject` una vez. | `DrawAssets`, `DrawAssetHeader`. |
| `private void Select(Object asset)` | Actualiza `selected`, `Selection.activeObject`, resetea scroll y repinta. | Sincroniza selección con Unity. | Clicks en listas/nodos. |
| `private void DrawAssetHeader(Object asset)` | Muestra título en negrita, botón `Ping` y ruta. | Ninguno. | `DrawAssets`, `DrawTree`. |
| `private void DrawSerializedInspector(Object asset)` | Cachea `SerializedObject`, dibuja propiedades deshabilitando `m_Script` e `id`, acota `prerequisiteLevel`, detecta IDs duplicados/vacíos (`RecomputeInvalidIdCache`) y ofrece botón de reparación. | Modifica propiedades de SOs con Undo. | `DrawSettings`, `DrawAssets`, `DrawTree`. |
| `private void RecomputeInvalidIdCache(Object asset, SerializedObject so)` | Verifica unicidad no vacía del campo `"id"` a través de los 7 catálogos. | Cachea booleano de validez. | `DrawSerializedInspector`. |
| `private static void DrawOptionalScript(Object asset)` | Si es `BallDefinition` con `CustomBehavior`, dibuja su editor temporal (`CreateEditor` + `DestroyImmediate`); ofrece botón `"Create custom ball/skill script"` vía `GaltonScriptTemplates.Generate`. | Puede crear/editar scripts `.cs`. | `DrawAssets`, `DrawTree`. |
| `private void CreateAsset(Type type, bool duplicate)` | Crea nuevo SO (o clona), genera prefab hermano para nuevas `BallDefinition`, asigna `id` único, guarda, ejecuta `SyncCatalogs()` y sincroniza escena si es `SkillDefinition`. | Crea archivos `.asset`/`.prefab` en disco. | `DrawAssets`. |
| `private void CreateChildSkill(SkillDefinition parent)` | Crea un `SkillDefinition` hijo en la carpeta del padre heredando rama/objetivo, coste `CostAt(0)*1.8f`, posición desplazada y `prerequisite = parent`. | Crea nuevo `.asset` de skill y sincroniza escena. | `DrawTree`. |
| `private BallController FindBasicPrefab()` | Localiza el prefab de `Basic Ball` como plantilla para nuevas bolas. | Lectura de `AssetDatabase`. | `CreateAsset`. |
| `private string NewUniqueId()` | Genera `Guid` hexadecimal garantizando ausencia de colisión en todos los catálogos. | Ninguno. | `CreateAsset`, `DrawSerializedInspector`. |
| `private bool EnsureSettings()` | Verifica o crea `Assets/Resources/BouncyBallySettings.asset`. | Puede crear asset Settings. | `DrawSettings`, `SyncCatalogs`. |
| `private bool SyncCatalogs()` | Sincroniza elecciones de `BatchConfigurationUI` (`CreateMissingBallChoices`) y rellena todos los arrays `ScriptableObject[]` coincidentes de `BouncyBallySettings`. | Mutación masiva de `BouncyBallySettings`. | Toolbar, `CreateAsset`, `SyncScene`. |
| `private static Type CatalogType(SerializedProperty array)` | Mapea nombre de campo o deduce el subtipo de `ScriptableObject` vía `TypeCache`. | Ninguno. | `SyncCatalogs`. |
| `private void RebuildNodeCache()` | Construye nodos ordenados del árbol desde `settings.skills`, formatea etiquetas/colores y detecta ciclos de prerrequisitos (`cycleNodes`). | Actualiza grafo cacheado. | `DrawTree`. |
| `private string FormatCategoryLabel(...)` / `FormatEffectLabel(...)` / `ResolveBranchAccent(...)` | Formatean subtítulos de categoría/efecto y color de acento por rama para tarjetas del grafo. | Ninguno. | `RebuildNodeCache`. |
| `private Vector2 GraphSize()` / `NodeSize()` / `ZoomLimits(...)` | Sanitizan y acotan dimensiones del grafo y zoom desde `settings`. | Ninguno. | `DrawTree`, `DrawGraph`. |
| `private void DrawTree()` | Renderiza barra del grafo (`Refresh`, `Fit`, `Focus Selected`, zoom, snap, filtros), lienzo `DrawGraph` y panel lateral inspector (`315px`). | Edita posiciones y prerrequisitos en grafo. | `OnGUI` (tab Tree). |
| `private bool MatchesTreeFilter(Node node)` | Evalúa filtro de rama y búsqueda textual en nodos. | Ninguno. | `DrawTree`. |
| `private void DrawGraph(...)` | Lienzo IMGUI interactivo: pan (botón medio/derecho), zoom anclado al cursor, rejilla de snap, aristas Bézier AA con culling y alerta roja de ciclos, tarjetas de nodos arrastrables con Undo agrupado. | Modifica `SkillDefinition.position` y `prerequisite`. | `DrawTree`. |
| `private Vector2 GraphPoint(...)` / `NodeRect(...)` | Transforman coordenadas normalizadas `[0..1]` (Y invertido) a espacio de scroll del grafo. | Ninguno. | `DrawGraph`. |
| `private void FinishDrag()` / `FinishPan()` | Colapsan grupo Undo y liberan `GUIUtility.hotControl`. | Finaliza interacción de puntero. | `OnDisable`, `DeleteSelected`, `DrawGraph`. |
| `private static void SetPosition(SkillDefinition skill, Vector2 value)` | Escribe `position` vía `SerializedProperty` sin crear Undo redundante y marca dirty. | Modifica SO. | `DrawGraph`. |
| `private static SkillDefinition Prerequisite(SkillDefinition skill)` / `HasCycle(...)` / `SetPrerequisite(...)` | Consultan `prerequisite`, previenen ciclos por recorrido de cadena y asignan nuevo padre válido. | Modifica `prerequisite` y `prerequisiteLevel`. | `RebuildNodeCache`, `DrawGraph`, `DrawTree`. |
| `private void DrawScene()` | Lista instancias vivas en escena de los 7 `SceneTypes` y dibuja su inspector por defecto guardando overrides de prefab. | Modifica escena abierta. | `OnGUI` (tab Scene). |
| `private static Component[] SceneComponents(Type type)` / `IsSceneComponent(...)` / `HierarchyPath(...)` | Buscan instancias reales de escena (incluyendo inactivas) ordenadas por ruta jerárquica. | Ninguno. | `DrawScene`. |
| `private void SyncScene()` | Ejecuta `SyncCatalogs()`, preserva posiciones del árbol, invoca `GaltonSceneBuilder.Sync()`, restaura posiciones y guarda assets. | Sincroniza escena con catálogos. | Toolbar. |
| `private static bool Finite(double value)` | `!NaN && !Infinity`. | Ninguno. | `RebuildNodeCache`. |

---

### `GaltonSceneBuilder.cs`
- **Archivo y clase:** [`Assets/Editor/GaltonSceneBuilder.cs`](../Assets/Editor/GaltonSceneBuilder.cs) — `public static class GaltonSceneBuilder` (251 líneas).
- **Responsabilidad:** Sincronizar automáticamente `BouncyBallySettings.asset`, los nodos `SkillNodeUI` de `SkillTreeController` (clonando faltantes y destruyendo obsoletos) y los botones de elección `choices` de `BatchConfigurationUI` dentro de la escena activa.
- **Ciclo de vida de Unity:** Ninguno.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `public static T FindInScene<T>() where T : Component` | Encuentra primera instancia en escena activa (`FindObjectsInactive.Include`). | Ninguno. | Llamado por `Sync`, `CreateMissingBallChoices`, `CreateSkillNode`. |
| `public static T[] Load<T>() where T : Object` | Carga todos los assets de tipo `T` bajo `Assets` ordenados por ruta. | Lectura de `AssetDatabase`. | Llamado por `Sync`. |
| `public static void Sync()` | Sincroniza catálogos de `BouncyBallySettings`; audita `SkillTreeController.nodeViews`, destruye nodos huérfanos, clona nodos faltantes desde un `SkillNodeUI` válido, actualiza posición/tamaño/textos (`UpdateNodeVisuals`), ajusta `graph.sizeDelta` y marca escena dirty. | Muta `Settings`, instancia/destruye `SkillNodeUI` en escena. | Llamado por `GaltonEditorWindow.SyncScene`, `CreateSkillNode`. |
| `private static void UpdateNodeVisuals(SkillNodeUI node)` | Actualiza `nameText`, `symbolText`, `statusText` (`$Cost | 0/Max`), `icon` y color de rama (`GaltonTheme.BranchColor`) con Undo. | Modifica prefabs/objetos en escena. | Llamado por `Sync`. |
| `private static Color BranchColor(SkillDefinition skill)` | Delega en `GaltonTheme.BranchColor(skill, GaltonTheme.Emerald)`. | Ninguno. | Llamado por `UpdateNodeVisuals`. |
| `public static void CreateMissingBallChoices(BallDefinition[] balls)` | Clona `BatchConfigurationUI.choices[0].button` para cada bola no-`RandomOnly` faltante y los dispone en cuadrícula de 4 columnas. | Instancia botones UI y marca escena dirty. | Llamado por `Sync`, `GaltonEditorWindow.SyncCatalogs`. |
| `public static void CreateSkillNode(SkillDefinition skill)` | Valida existencia de `SkillTreeController` en escena y llama `Sync()`. | Sincroniza árbol en escena. | Llamado por `GaltonEditorWindow.CreateAsset`, `CreateChildSkill`. |
| `private static void SetArray<T>(SerializedObject data, string field, T[] values) where T : Object` | Sobrescribe un array serializado de `ObjectReference`. | Muta `SerializedObject`. | Llamado por `Sync`. |
| `public static void Assign(Object target, params object[] fields)` | Asigna pares `(nombreCampo, Object)` con `Undo.RecordObject` y `SetDirty`. | Modifica asset/componente. | Llamado por `GaltonScriptTemplates.CompletePending`. |

---

### `GaltonScriptTemplates.cs`
- **Archivo y clase:** [`Assets/Editor/GaltonScriptTemplates.cs`](../Assets/Editor/GaltonScriptTemplates.cs) — `[InitializeOnLoad] public static class GaltonScriptTemplates` (98 líneas). Clase privada: `Pending`.
- **Responsabilidad:** Generar plantillas `.cs` para nuevas subclases de `BallBase` o `SkillAction` desde `GaltonEditorWindow` y completar su vinculación tras la recompilación de scripts usando `EditorPrefs` y `EditorApplication.delayCall`. *(Nota: las 11 bolas reales del proyecto usan `BallBehaviour`, no subclases de `BallBase`.)*
- **Variables y configuración clave:** `PendingKey` (`"Galton.Editor.PendingScript.v2." + Application.dataPath`), `HasPending`.
- **Callbacks:** Constructor estático `[InitializeOnLoad]` registra `EditorApplication.delayCall += CompletePending;`.
- **Catálogo completo de métodos:**

| Firma exacta | Lógica paso a paso | Efectos secundarios | Relación de llamadas |
|---|---|---|---|
| `static GaltonScriptTemplates()` | Registra `CompletePending` en `EditorApplication.delayCall`. | Hook post-compilación. | Automático tras Domain Reload. |
| `public static void Generate(Object target, bool ball)` | Pide ruta `.cs`, valida PascalCase y colisión de tipos en `TypeCache`, escribe plantilla `BallBase` o `SkillAction`, guarda `Pending` en `EditorPrefs` e importa asset. | Crea archivo `.cs` y dispara compilación C#. | Llamado por `GaltonEditorWindow.DrawOptionalScript`. |
| `public static void CompletePending()` | Espera fin de compilación; si `ball`, reemplaza `BallBase` en el prefab conservando `BallController` vía JSON y reasigna `BallDefinition.prefab`; si `skill`, crea asset `SkillAction` y fija `SkillEffect.Custom`; borra `PendingKey` y guarda. | Modifica `.prefab` y `.asset`, borra `EditorPrefs`. | `delayCall` y botón `"Retry linking"` de `GaltonEditorWindow`. |
| `public static void CancelPending()` | Elimina `PendingKey` de `EditorPrefs`. | Cancela vinculación pendiente. | Botón `"Cancel pending link"` de `GaltonEditorWindow`. |

---

## Verificación de Escena (`Mayne.unity`), Prefabs y Puntos `[Configurado en Inspector / Pendiente de verificar]`

La inspección directa de [`Assets/Scenes/Mayne.unity`](../Assets/Scenes/Mayne.unity) (5.336 objetos YAML), [`Assets/Prefab/`](../Assets/Prefab) y [`Assets/Resources/BouncyBallySettings.asset`](../Assets/Resources/BouncyBallySettings.asset) confirma:

1. **Cableado de escena verificado (`0` scripts faltantes, `0` `UnityEvent`s en Inspector):**
   - **24 scripts `MonoBehaviour` activos en escena:** `GameManager`, `GaltonBoard`, `PinModuleInventory`, `ProgressionSystem`, `RewardCollection`, `BallSpawner`, `SkillTreeController`, `SkillNodeUI` (×107), `SkillTreeLines`, `UIDragArea`, `GamePresentation`, `BallBatchCard` (×5), `BatchConfigurationUI`, `PinWorkshopUI`, `ProgressionUI`, `DistributionChart`, `GamblingPanel`, `RouletteWheel`, `OptionsUI`, `UIButtonMotion` (×224 de 226 botones), `SoundManager`, `MusicFolderPlayer`, `GaltonEffects`, `SlotView` (×9).
   - **Cámara y Luces:** `Main Camera` ortográfica (`size=5`, fondo `#0E0D0C`, `Physics2DRaycaster`, URP PostProcessing + SMAA), `Global Light 2D` (`0.62`), `Board Spotlight` (`0.48`), `Global Volume` (`Assets/Settings/DefaultVolumeProfile.asset`), `Canvas` (`ScreenSpaceOverlay` `1600x900`), `EventSystem` + `InputSystemUIInputModule` (`DefaultInputActions`).
   - **Prefabs de Bola (`Ball.prefab` + 11 extra):** Todos tienen **exactamente** `Transform`, `SpriteRenderer` (`Sprite-Lit-Default`), `BallController`, `BallBase` y `BallVisualEffects` — sin `Rigidbody2D` ni `Collider2D`.
   - **Prefab `Pin.prefab`:** `SpriteRenderer`, `Pin` (`initialUpgradeCost=20`, `upgradeCostMultiplier=1.8`), `CircleCollider2D` (`isTrigger=1`, `radius=1.2`), hijo `ModifierSymbol` (`TextMeshPro`, `sortingOrder=10`, inactivo).
2. **Elementos clasificados como `[Configurado en Inspector / Pendiente de verificar]` en caso de modificar la escena en el Editor:**
   - Integridad de las 35+ referencias UI de `GamePresentation`, las 13 referencias de `SkillTreeController` y los `128` objetos pre-asociados en `GaltonEffects.floatingLabels` ante futuras ediciones en Unity Editor.
   - `DrawMode` configurado en el `SpriteRenderer` de `Slot 1..9` dentro de `Mayne.unity` (necesario en modo `Sliced` o `Tiled` para que `plate.size` en `SlotView.Setup` escale visualmente la placa; no se verificó el `m_DrawMode` individual dentro del YAML de escena).
   - Asignación manual de `AudioClip`s en los 16 slots de `SoundManager` (actualmente todos `null` en escena; funciona mediante síntesis procedural).
   - Valores específicos de los 37 `ChallengeDefinition`, 32 `RewardDefinition` y 107 `SkillDefinition` individuales en caso de balanceo externo en `DataExports/*.xlsx` sin re-exportar/sincronizar.

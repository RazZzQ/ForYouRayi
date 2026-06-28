# Fase 4 - Base jugable del Mundo 1

## Estado

- Implementación compilada con 0 errores.
- `EscenaInicial` ya contiene `World1FlowController`.
- El Player ya contiene `PlayerEquipmentController` y `HotbarController`.
- El HUD visual de hotbar y el indicador direccional necesitan montar sus elementos UI.
- No se implementó el Mundo 2; los contratos quedaron preparados para reutilizarse.

## Arquitectura física del Player

Se eligió `CharacterController` como única autoridad de movimiento porque `NewPlayerController`
ya estaba construido alrededor de `CharacterController.Move`.

En `EscenaInicial`:

- El `Rigidbody` del Player quedó `Is Kinematic = true` y `Use Gravity = false`.
- El `CapsuleCollider` físico duplicado quedó desactivado.
- El `CharacterController` permanece activo.
- `NewPlayerController` vuelve a neutralizar esos componentes en runtime como protección.

Esto elimina la pelea entre DOTween, Rigidbody y CharacterController durante cinemáticas.

## Bloqueo de control

`NewPlayerController` mantiene bloqueos independientes:

- `Cinematic`
- `Dialogue`
- `Minigame`
- `Inventory`
- `Interaction`
- `Transition`
- `Equipment`
- `Legacy`

Cada sistema libera solamente su propia razón. Por ejemplo, terminar un diálogo no devuelve
el movimiento si todavía existe el bloqueo `Cinematic`.

La API antigua `SetControlEnabled` sigue disponible, pero el flujo principal ya usa
`SetControlLocked(reason, locked)`.

## Movimiento

Campos recomendados en `NewPlayerController`:

| Campo | Valor |
|---|---:|
| Walk Speed | 4.5 |
| Sprint Speed | 7 |
| Acceleration | 18 |
| Sprint Acceleration | 15 |
| Deceleration | 22 |
| Air Control | 0.55 |
| Jump Height | 1.2 |
| Gravity | -20 |
| Rise Gravity Multiplier | 1 |
| Fall Gravity Multiplier | 1.65 |
| Coyote Time | 0.12 |
| Jump Buffer Time | 0.14 |
| Max Fall Speed | 35 |
| Sprint FOV Offset | 4 |

Se añadieron aceleración/desaceleración separadas, transición de sprint, control aéreo,
coyote time, jump buffering, caída más rápida, límite de caída, feedback de aterrizaje,
pasos opcionales y FOV de sprint opcional.

## ItemDefinition

Campos nuevos:

- `Can Equip`
- `Can Use`
- `Can Place`
- `Max Stack`
- `Prefab In Hand`
- `Placeable Prefab`
- `Held Local Position`
- `Held Local Euler`
- `Held Local Scale`

El ramo ya está marcado como equipable. Los fragmentos permanecen como objetos de misión.

## Hotbar de tres slots

`HotbarController`:

- Usa teclas `1`, `2`, `3`.
- Permite rueda del mouse.
- Solo guarda IDs; no elimina objetos del inventario.
- Limpia automáticamente referencias a objetos consumidos.
- Equipa en mano solamente si `Can Equip` está activo.
- Autoasigna nuevos objetos equipables al primer slot vacío.

`PlayerEquipmentController`:

- Instancia `Prefab In Hand`.
- Desactiva colliders y física del objeto sostenido.
- Anima equipar y guardar.
- Bloquea uso durante la transición.
- Reutiliza `HeldBouquetController` para el ramo.

## Montaje del HUD de hotbar

1. En el Canvas de gameplay crea `HotbarHUDRoot`, anclado abajo al centro.
2. Añade `HotbarHUD`.
3. Crea tres hijos del mismo tamaño: `Slot1`, `Slot2`, `Slot3`.
4. Añade `HotbarSlotView` a cada hijo.
5. En cada slot asigna `Icon`, `Slot Number Text`, `Item Name Text`, `Amount Text`,
   `Empty State`, `Selected State` y opcionalmente `Select Button`.
6. Asigna los tres `HotbarSlotView` al array `Slots` de `HotbarHUD`.
7. `Hotbar` puede quedar vacío: se encuentra automáticamente.

Para asignar desde el inventario:

1. Crea tres botones en la vista de detalles: `Asignar 1`, `Asignar 2`, `Asignar 3`.
2. Asigna el `HotbarController` del Player al campo `Hotbar` de `InventoryPanelUI`.
3. Coloca los botones en `Assign To Slot Buttons` en orden 1, 2 y 3.

## Flujo del Mundo 1

`World1FlowController` está en `GameSytems` y tiene asignadas las tres quests.

Estados:

1. `Awakening`
2. `InvestigateFracture`
3. `PortalArrival`
4. `TalkToSpirit`
5. `CollectPieces`
6. `ReturnToSpirit`
7. `PortalAssembly`
8. `PortalReady`

El controlador coordina, pero no reemplaza `QuestManager`. Bloquea piezas, espíritu,
trigger y reconstrucción cuando el estado no corresponde.

`Persist State In Player Prefs` está desactivado durante desarrollo. Actívalo cuando quieras
continuidad entre sesiones. Usa `Reset Flow For Testing` antes de repetir el ciclo completo.

## Estados de piezas

Cada `PortalPieceRuntime` usa:

- `Locked`
- `Unlocking`
- `Unlocked`
- `Collected`

Se evita abrir dos minijuegos simultáneos, recoger dos veces el mismo ID, volver a bloquear
una pieza liberada y notificar dos veces la misión.

`InventoryHUD` ahora muestra `Piezas selladas: 0/6` y admite punch/sonido opcional.

## Piezas con varios minijuegos

La secuencia se configura en el `PortalPieceId` de cada pieza original del portal. Al explotar,
`PortalCrash` copia la configuración al clon runtime.

Para una pieza pequeña deja `Unlock Sequence` vacío: ejecutará un minijuego aleatorio.

Para una pieza grande añade pasos:

| Paso | Mini Game Id | Context Tag | Difficulty |
|---|---|---|---:|
| 1 | skillcheck | portal_key | 3 |
| 2 | skillcheck | portal_key | 5 |
| 3 | skillcheck | portal_key | 7 |

Desactiva `Randomize Difficulty From Importance` para respetar esos números.
`Restart Sequence On Fail` reinicia toda la secuencia para ese paso.
`Keep Completed Steps After Failure` conserva pasos superados cuando el fallo no exige reinicio.

## Base de minijuegos futuros

`MiniGameBehaviourBase` ofrece:

- Inicio común mediante `Begin`.
- `CompleteMinigame`.
- `FailMinigame`.
- `CancelMinigame`.
- Eventos `On Started`, `On Success`, `On Fail`, `On Cancelled`, `On Exit`.

`MiniGameManager.Play(id, ...)` permite que una pieza solicite un minijuego concreto.
`PlayRandom` conserva el comportamiento anterior.

## Skill Check corregido

Correcciones:

- Una pulsación se evalúa una sola vez por frame.
- La entrada se valida en `LateUpdate`, después de mover visualmente la aguja.
- El ángulo se calcula desde la posición visual de `Needle Tip`.
- El centro de la zona respeta `Fill Origin`, `Fill Clockwise`, Canvas y escala.
- La zona amarilla de éxito ahora suma progreso; ya no penaliza por defecto.
- Se usa realmente una pausa entre checks.
- Se exige distancia angular y tiempo mínimo de reacción.
- Existe fallback opuesto a la aguja si no aparece una combinación válida.
- Una combinación marcada como injusta no aplica penalización.
- Se añadieron tolerancia en grados, píxeles y valor normalizado.
- Debug opcional muestra aguja, centro, límites, tolerancia y motivo.

Valores aplicados en `MG_SkillCheck_UI`:

- `Success Tolerance Pixels = 6`
- `Success Tolerance Normalized = 0.008`
- `Spawn Delay = 0.35`
- `Min Zone Spacing Normalized = 0.20`
- `Min Reaction Time = 0.55`
- `Min Time Between Checks = 0.30`
- `Grace Window After Success = 0.18`
- `Prevent Impossible Patterns = true`
- `Success Zone Counts As Hit = true`
- `Gain Success = 0.25`

## Indicador de dirección

Para usar `PortalPieceTrackerHUD`:

1. Crea en el Canvas un root pequeño con una flecha y un TMP para distancia.
2. Añade `PortalPieceTrackerHUD`.
3. Asigna `Direction Arrow`, `Distance Text` y `Visual Root`.
4. Player, cámara y flujo se encuentran automáticamente, pero pueden asignarse.
5. Valores recomendados: `Hide Within Distance = 4`, `Max Tracking Distance = 150`.

## Audio opcional

Se añadieron slots opcionales para:

- Pasos, salto y aterrizaje.
- Equipar, guardar y cambiar slot.
- Completar un paso, desbloquear y recoger pieza.
- Acierto y fallo de Skill Check.

Un clip vacío no genera errores.

## Prueba completa

1. Abre `EscenaInicial` y verifica que Unity terminó de compilar.
2. Pulsa Play y completa el despertar sin tocar movimiento.
3. Confirma que el Player no cae ni sale del mapa.
4. Termina el opening y comprueba la quest `Investigar la fractura`.
5. Entra al trigger y comprueba portal, espíritu y diálogo.
6. Confirma que no puedes moverte durante diálogo/cinemática.
7. Confirma que aparece la quest de seis piezas.
8. Intenta una pieza pequeña con secuencia vacía.
9. Comprueba que el Skill Check acepta lo que se ve dentro de la zona.
10. Comprueba que el siguiente arco deja tiempo de reacción.
11. Completa el minijuego y recoge la pieza.
12. Comprueba inventario, contador y partículas apagadas.
13. Configura una pieza grande con tres pasos en `PortalPieceId`.
14. Completa los tres pasos y confirma el progreso entre pasos.
15. Recoge el ramo y verifica autoasignación a la hotbar.
16. Cambia entre slots con `1`, `2`, `3` y rueda.
17. Abre inventario y verifica que el Player permanece bloqueado.
18. Reúne las seis piezas y comprueba `ReturnToSpirit`.
19. Habla con el espíritu una sola vez y completa la reconstrucción.
20. Confirma que el flujo termina en `PortalReady`.

## Warnings importantes

- `MiniGameManager no está disponible`: falta el sistema global o se destruyó.
- `No existe el minijuego`: el `Mini Game Id` no coincide con `MiniGameDefinition.id`.
- `Item no es equipable`: activa `Can Equip`, `Can Use` o `Can Place`.
- `Prefab In Hand o Hand Anchor`: falta una referencia para un objeto equipable.
- `Transición rechazada`: un trigger o NPC intentó avanzar fuera de orden.
- Los warnings restantes de `SceneColorFeature` pertenecen a APIs URP obsoletas y no a esta fase.

## Scripts revisados y modificados

Principales: `NewPlayerController`, `PlayerInteractor`, `DialogueSystem`,
`MiniGameManager`, `MiniGame_SkillCheck`, `PortalPieceRuntime`, `PortalPieceId`,
`PortalCrash`, `SpiritGuideNPC`, `StartIntroOnTrigger`, `InventorySystem`,
`InventoryPanelUI`, `InventoryHUD`, `ItemDefinition`, `HeldBouquetController`,
`OpeningAwakeningCinematic`, `PortalFirstContactCinematic`,
`PortalAssemblyCinematic` y `PortalAbsorptionSequence`.

Nuevos: `World1FlowController`, `PlayerEquipmentController`, `HotbarController`,
`HotbarHUD`, `HotbarSlotView`, `PortalPieceTrackerHUD` y `MiniGameBehaviourBase`.

Los scripts completos están en sus archivos fuente dentro de `Assets/Scripts/NewScriptsGame`.

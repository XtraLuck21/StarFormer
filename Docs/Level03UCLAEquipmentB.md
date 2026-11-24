# UCLA equipment B

Approved final Star evolution: existing Trojan helmet A and ceremonial armor B, plus a short spear and cardinal sun shield. Accessories are decorative and only appear in Level03-UCLA. The current Star glow is preserved.

`Level03StarEquipment` derives the outfit from the scene on creation. The same outfit returns after UCLA checkpoint/death reloads; possession hides all Star equipment. Restart Level returns to Fire Rope with no earned equipment. No colliders, movement settings, attack capabilities, puzzle rules, checkpoint definitions or Navigation changes.

## Assets and installation

- `Assets/Art/Level03UCLAEquipment/TrojanWeaponsB.png`: built-in imagegen output, source alpha retained. Two sprites sliced using alpha bounds. Technical/source details and prompt summary are in the adjacent manifest.
- `StarFormer/Level03/Apply UCLA Equipment B`: repeatable import and scene wiring; only two sprite references added to UCLA scene.
- `StarFormer/Level03/Verify UCLA Equipment B`: Play Mode appearance integration probes.

## Actual verification

Passed in the open Unity 6000.3.22f1 editor:
- Carrier retains armor/helmet without weapons.
- Carrier exit to UCLA: full equipment visible after fade.
- UCLA checkpoint retry preserves full outfit.
- Fan possession hides all Star equipment; checkpoint retry restores it.
- Death recovery restores full outfit.
- Restart Level removes all earned outfit pieces on Fire Rope.
- Direct UCLA entry shows full outfit.
- Each recovery has one appearance root, no equipment colliders, and timeScale 1.

Carrier exit was reached by explicit test placement. These are appearance/recovery integration checks, not a fresh complete puzzle playthrough. Runtime close-up and normal camera captures were visually inspected. Asset RGBA/size validation passed; project reference checker reported zero errors and six pre-existing naming warnings. No build/export test performed.

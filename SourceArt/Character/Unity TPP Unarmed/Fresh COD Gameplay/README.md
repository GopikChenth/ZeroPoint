# Zero Point gameplay animation replacement

Built for the current ZeroPointLoadout prefab in Unity 6000.6.3f1. This uses the existing Generic player and weapon rigs, controller graphs and Generated/Upper.mask. Keep the original game assets installed. No Manny model or FBX import is needed.

## Install in Zero_Point

1. Save your work, exit Play Mode and close Prefab Mode. Keep a backup of Assets/_Project/ThirdPerson/Resources/ZeroPointLoadout.prefab.
2. Choose Assets > Import Package > Custom Package and import FreshCOD.unitypackage with everything selected. Alternatively merge the supplied Assets folder into the project root, including all .meta files. Use one method.
3. After compilation choose Tools > Zero Point > Apply Fresh COD. This saves four controller assignments on the loadout prefab. Start a new gameplay session to spawn the updated loadout. Existing scene overrides may need separate attention.
4. To switch back, exit Play Mode and choose Tools > Zero Point > Restore Original Controllers before removing FreshCOD. This reassigns the four original controllers. The tool expects the same four standard controller paths in each direction.

## Coverage and testing

379 player clips and six weapon clips cover 382 source assets. Each weapon has separate fire and reload takes. The copied controllers preserve the graph and redirect the motion references. In staging, Unity loaded all 385 distinct clips and checked their curve paths against the prefab hierarchy. The live prefab was left untouched.

mapping.csv maps each GUID and take ID to a file under Assets/FreshCOD. Primary CAST identifies the main raw animation where applicable. 72 primary source IDs were reused across variants. There are 343 distinct generated curve sets. The three weapon fire cycles are procedural. Aim, recoil, jump phases, stance changes, directional movement and traversal include adaptations. These are native 30 fps .anim files.

Play-test before shipping. Check foot sliding and turns, ADS and hand placement, magazine contact, event timing, jump and landing transitions, and ledge or vault root motion. The clips do not copy original animation events. No live gameplay or visual pass was performed. Regenerating the original loadout may reset controller assignments.

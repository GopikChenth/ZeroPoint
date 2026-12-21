# Animation progress

Snapshot of the local Unity project on 2026-12-20. Start with the coverage table for movement priorities. The inventory below covers individual Unity animation source files, including candidates and older clips.

## Current Animator integration

`██████████████░░░░░░` **70%** · **382 of 547** animation assets referenced by the current gameplay Animators.

The denominator includes legacy clips and candidates. Visual sign-off is tracked by animation family in the coverage table below.

## Progress by loadout

Each row measures clip slots wired for one animation on one loadout. Eight-way movement has eight slots. Individual actions have one. These counts show Animator integration. The review column describes the visual checks still needed.

### Unarmed

#### Standing movement and slide

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Walk | `██████████` **8/8** | `Unarmed_Walk`. Foot sliding, diagonal blends, and low-speed stride. |
| Run / jog | `██████████` **8/8** | `Unarmed_Jog`. Foot contact through acceleration and pace changes. |
| Sprint | `██████████` **8/8** | `Unarmed_Sprint`. Stride at speed and transitions into braking and jumping. |
| Tactical sprint | `██████████` **1/1** | `Unarmed_Tactical` · `Anim_ZP_TPP_Loco_TacSprint_Fwd_Unarmed_Adapted_RM_001.fbx`. Forward loop. Check entry and exit blends. |
| Slide | `██████████` **1/1** | `Unarmed_Slide` · `Anim_ZP_TPP_Unarmed_Slide_Fwd_RM_001.fbx`. Selected when loadout slides are enabled. Check steering, ground contact, and cancels. |
| Standing turn left | `██████████` **1/1** | `Unarmed_TurnLeft_90` · `Unarmed_TurnLeft_90.fbx`. Foot plant and final facing. |
| Standing turn right | `██████████` **1/1** | `Unarmed_TurnRight_90` · `Unarmed_TurnRight_90.fbx`. Foot plant and final facing. |
| Standing ready idle | `██████████` **1/1** | `Unarmed_Idle_Ready`. Foot planting and weight shift. |

#### Crouch

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Crouch idle | `██████████` **1/1** | `Unarmed_Crouch_Idle` · `Anim_ZP_TPP_Loco_CrouchIdle_Unarmed_Adapted_InPlace_001.fbx`. Stable stance and planted feet. |
| Crouch walk | `██████████` **8/8** | `Unarmed_Crouch_Walk`. Low-speed stride and diagonal transitions. |
| Crouch entry | `██████████` **1/1** | `Unarmed_Crouch_Entry` · `Anim_ZP_TPP_Loco_CrouchEntry_Unarmed_Adapted_InPlace_001.fbx`. Continuous pose and height during the blend. |
| Crouch exit | `██████████` **1/1** | `Unarmed_Crouch_Exit` · `Anim_ZP_TPP_Loco_CrouchExit_Unarmed_Adapted_InPlace_001.fbx`. Clearance and continuity on standing. |
| Crouched turn left | `██████████` **1/1** | `Unarmed_Crouch_TurnLeft_90` · `Unarmed_Crouch_TurnLeft_90.fbx`. Planted foot and stance height. |
| Crouched turn right | `██████████` **1/1** | `Unarmed_Crouch_TurnRight_90` · `Unarmed_Crouch_TurnRight_90.fbx`. Planted foot and stance height. |

#### Prone

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Prone idle | `██████████` **1/1** | `Unarmed_ProneIdle` · `Unarmed_ProneIdle.anim`. Ground and weapon clearance. |
| Prone crawl | `██████████` **8/8** | `Unarmed_ProneCrawl`. Loop seams and ground contact in each direction. |
| Stand to prone | `██████████` **1/1** | `Unarmed_StandToProne` · `Anim_ZP_TPP_Loco_StandToProne_Fwd_Unarmed_Adapted_RM_001.fbx`. Hand and knee contact. |
| Prone to stand | `██████████` **1/1** | `Unarmed_ProneToStand` · `Anim_ZP_TPP_Loco_StandToProne_Fwd_Unarmed_Adapted_RM_001.fbx`. Overhead clearance and foot placement. Uses the stand-to-prone source take. |
| Crouch to prone | `██████████` **1/1** | `Unarmed_CrouchToProne` · `Anim_ZP_TPP_Unarmed_CrouchToProne_001.fbx`. Elbow and knee contact. |
| Prone to crouch | `██████████` **1/1** | `Unarmed_ProneToCrouch` · `Anim_ZP_TPP_Unarmed_ProneToCrouch_001.fbx`. Clearance and continuity into crouch locomotion. |
| Prone strike | `██████████` **1/1** | `Unarmed_ProneStrike` · `Anim_ZP_TPP_Prone_Strike_001.fbx`. Ground contact and return to idle. |

#### Jump and landing

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Heavy landing | `██████████` **1/1** | `Unarmed_HardLand` · `Anim_ZP_TPP_Unarmed_HardLand_001.fbx`. Impact pose and recovery into locomotion. |
| Jump takeoff | `██████████` **1/1** | `Unarmed_Jump_Takeoff` · `Anim_ZP_TPP_JumpStart_Unarmed_001.fbx`. Anticipation against the beginning of ascent. |
| Jump ascent and fall | `██████████` **1/1** | `Unarmed_Jump_Airborne` · `Anim_ZP_TPP_JumpAir_Unarmed_001.fbx`. Apex and long-fall timing. |
| Jump touchdown | `██████████` **1/1** | `Unarmed_Jump_Touchdown` · `Anim_ZP_TPP_JumpLand_Unarmed_001.fbx`. Foot contact on landing. |

#### Vault, mantle, and ledge traversal

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Low vault | `██████████` **1/1** | `Unarmed_VaultLow` · `Anim_ZP_TPP_RailVault_001.fbx`. Supporting hand and trailing foot clearance. |
| Vault | `██████████` **1/1** | `Unarmed_Vault` · `Anim_ZP_TPP_Loco_Vault_Fwd_Unarmed_Adapted_RM_001.fbx`. Clearance on both sides of the obstacle. |
| Mantle | `██████████` **1/1** | `Unarmed_Mantle` · `Anim_ZP_TPP_Loco_Mantle_Fwd_Unarmed_Adapted_RM_001.fbx`. Hand plant and foot placement on top. |
| High mantle | `██████████` **1/1** | `Unarmed_MantleHigh` · `Anim_ZP_TPP_Loco_MantleHigh_Fwd_Unarmed_Adapted_RM_001.fbx`. Reach, knee clearance, and hand release. |
| Ledge catch | `██████████` **1/1** | `Unarmed_Grab` · `Anim_ZP_TPP_LedgeCatch_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Ledge hang | `██████████` **1/1** | `Unarmed_Hang` · `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy left | `██████████` **1/1** | `Unarmed_ShimmyL` · `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy right | `██████████` **1/1** | `Unarmed_ShimmyR` · `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Climb from hang | `██████████` **1/1** | `Unarmed_Climb` · `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Drop from ledge | `██████████` **1/1** | Reuses `Unarmed_Jump_Airborne` after release. Check hand release, fall entry, and landing. |

#### Handling and weapon motion

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Standing melee | `██████████` **1/1** | `Unarmed_Melee` · `Anim_ZP_TPP_Knife_Stab_Adapted_Upper_001.fbx`. Upper-body blend while moving. |

### Armed — pistol

#### Standing movement and slide

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Walk | `██████████` **8/8** | `Pistol_Walk`. Foot sliding, diagonal blends, and low-speed stride. |
| Run / jog | `██████████` **8/8** | `Pistol_Jog`. Foot contact through acceleration and pace changes. |
| Sprint | `██████████` **8/8** | `Pistol_Sprint`. Stride at speed and transitions into braking and jumping. |
| Tactical sprint | `██████████` **1/1** | `Pistol_Tactical` · `Anim_ZP_TPP_PistolParis30_TacSprintFwd_001.fbx`. Forward loop. Check entry and exit blends. |
| Slide | `██████████` **1/1** | `Pistol_Slide` · `Anim_ZP_TPP_PistolParis30_Slide_RM_001.fbx`. Selected when loadout slides are enabled. Check steering, ground contact, and cancels. |
| Standing turn left | `██████████` **1/1** | `Pistol_TurnLeft_90` · `Anim_ZP_TPP_PistolParis30_Turn90Left_RM_001.fbx`. Foot plant and final facing. |
| Standing turn right | `██████████` **1/1** | `Pistol_TurnRight_90` · `Anim_ZP_TPP_PistolParis30_Turn90Right_RM_001.fbx`. Foot plant and final facing. |
| Standing hip-fire idle | `██████████` **1/1** | `Pistol_Idle_Hipfire` · `Anim_ZP_TPP_PistolParis30_StandIdle_001.fbx`. Hand and weapon alignment. |
| Standing ADS idle | `██████████` **1/1** | `Pistol_Idle_ADS`. Sight and shoulder alignment. |
| ADS walk | `██████████` **8/8** | `Pistol_ADS_Walk`. Aim stability while changing direction. |

#### Crouch

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Crouch idle | `██████████` **1/1** | `Pistol_Crouch_Idle` · `Anim_ZP_TPP_PistolParis30_CrouchIdle_001.fbx`. Stable stance and planted feet. |
| Crouch walk | `██████████` **8/8** | `Pistol_Crouch_Walk`. Low-speed stride and diagonal transitions. |
| Crouch entry | `██████████` **1/1** | `Pistol_Crouch_Entry` · `Anim_ZP_TPP_PistolParis30_CrouchEntry_001.fbx`. Continuous pose and height during the blend. |
| Crouch exit | `██████████` **1/1** | `Pistol_Crouch_Exit` · `Anim_ZP_TPP_PistolParis30_CrouchExit_001.fbx`. Clearance and continuity on standing. |
| Crouched turn left | `██████████` **1/1** | `Pistol_Crouch_TurnLeft_90` · `Pistol_Crouch_TurnLeft_90.fbx`. Planted foot and stance height. |
| Crouched turn right | `██████████` **1/1** | `Pistol_Crouch_TurnRight_90` · `Pistol_Crouch_TurnRight_90.fbx`. Planted foot and stance height. |

#### Prone

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Prone idle | `██████████` **1/1** | `Pistol_ProneIdle` · `Anim_ZP_TPP_PistolParis30_ProneIdle_001.fbx`. Ground and weapon clearance. |
| Prone crawl | `██████████` **8/8** | `Pistol_ProneCrawl`. Loop seams and ground contact in each direction. |
| Stand to prone | `██████████` **1/1** | `Pistol_StandToProne` · `Anim_ZP_TPP_PistolParis30_StandToProne_RM_001.fbx`. Hand and knee contact. |
| Prone to stand | `██████████` **1/1** | `Pistol_ProneToStand` · `Anim_ZP_TPP_PistolParis30_ProneToStand_RM_001.fbx`. Overhead clearance and foot placement. |
| Crouch to prone | `██████████` **1/1** | `Pistol_CrouchToProne` · `Anim_ZP_TPP_Pistol_CrouchToProne_001.fbx`. Elbow and knee contact. |
| Prone to crouch | `██████████` **1/1** | `Pistol_ProneToCrouch` · `Anim_ZP_TPP_Pistol_ProneToCrouch_001.fbx`. Clearance and continuity into crouch locomotion. |

#### Jump and landing

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Heavy landing | `██████████` **1/1** | `Pistol_HardLand` · `Anim_ZP_TPP_Pistol_HardLand_001.fbx`. Impact pose and recovery into locomotion. |
| Jump, fall, and touchdown | `██████████` **1/1** | `Pistol_Jump_Flight` · `Anim_ZP_TPP_PistolParis30_Jump_001.fbx`. One phase-driven take. Review timing against flight and ground contact. |

#### Vault, mantle, and ledge traversal

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Low vault | `██████████` **1/1** | `Pistol_VaultLow` · `Anim_ZP_TPP_PistolParis30_VaultLow_RM_001.fbx`. Supporting hand and trailing foot clearance. |
| Vault | `██████████` **1/1** | `Pistol_Vault` · `Anim_ZP_TPP_PistolParis30_Vault_RM_001.fbx`. Clearance on both sides of the obstacle. |
| Mantle | `██████████` **1/1** | `Pistol_Mantle` · `Anim_ZP_TPP_PistolParis30_Mantle_RM_001.fbx`. Hand plant and foot placement on top. |
| High mantle | `██████████` **1/1** | `Pistol_MantleHigh` · `Anim_ZP_TPP_PistolParis30_MantleHigh_RM_001.fbx`. Reach, knee clearance, and hand release. |
| Ledge catch | `██████████` **1/1** | `Unarmed_Grab` · `Anim_ZP_TPP_LedgeCatch_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Ledge hang | `██████████` **1/1** | `Unarmed_Hang` · `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy left | `██████████` **1/1** | `Unarmed_ShimmyL` · `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy right | `██████████` **1/1** | `Unarmed_ShimmyR` · `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Climb from hang | `██████████` **1/1** | `Unarmed_Climb` · `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Drop from ledge | `██████████` **1/1** | Reuses `Pistol_Jump_Flight` after release. Check hand release, fall entry, and landing. |

#### Handling and weapon motion

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Raise to aim | `██████████` **1/1** | `Pistol_ADSIn` · `Anim_ZP_TPP_PistolParis30_ADSIn_001.fbx`. Check grip and timing. |
| Lower from aim | `██████████` **1/1** | `Pistol_ADSOut` · `Anim_ZP_TPP_PistolParis30_ADSOut_001.fbx`. Check grip and timing. |
| Equip | `██████████` **1/1** | `Pistol_Equip` · `Anim_ZP_TPP_PistolParis30_Equip_Upper_001.fbx`. Check grip and timing. |
| First raise | `██████████` **1/1** | `Pistol_RaiseFirst` · `Anim_ZP_TPP_PistolParis30_RaiseFirst_Upper_001.fbx`. Check grip and timing. |
| Inspect | `██████████` **1/1** | `Pistol_Inspect` · `Anim_ZP_TPP_PistolParis30_Inspect_Upper_001.fbx`. Check grip and timing. |
| Melee | `██████████` **1/1** | `Pistol_Melee` · `Anim_ZP_TPP_PistolParis30_Melee_Upper_001.fbx`. Check grip and timing. |
| Hip fire | `██████████` **1/1** | `Pistol_HipFire` · `Anim_ZP_TPP_PistolParis30_HipFire_Upper_001.fbx`. Check grip and timing. |
| ADS fire | `██████████` **1/1** | `Pistol_ADSFire` · `Anim_ZP_TPP_PistolParis30_ADSFire_Upper_001.fbx`. Check grip and timing. |
| Reload | `██████████` **1/1** | `Pistol_Reload` · `Anim_ZP_TPP_PistolParis30_Reload_Upper_001.fbx`. Check grip and timing. |
| Empty reload | `██████████` **1/1** | `Pistol_ReloadEmpty` · `Anim_ZP_TPP_PistolParis30_ReloadEmpty_Upper_001.fbx`. Check grip and timing. |
| Fast reload | `██████████` **1/1** | `Pistol_ReloadFast` · `Anim_ZP_TPP_PistolParis30_ReloadFast_Upper_001.fbx`. Check grip and timing. |
| Fast empty reload | `██████████` **1/1** | `Pistol_ReloadEmptyFast` · `Anim_ZP_TPP_PistolParis30_ReloadEmptyFast_Upper_001.fbx`. Check grip and timing. |
| Weapon prop rest | Static | `Rest` has no motion clip. |
| Weapon prop fire | `██████████` **1/1** | `Fire` · `Pistol.fbx`. Verify synchronization with the body animation. |
| Weapon prop reload | `██████████` **1/1** | `Reload` · `Pistol.fbx`. Verify synchronization with the body animation. |

### Armed — rifle

#### Standing movement and slide

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Walk | `██████████` **8/8** | `Rifle_Walk`. Foot sliding, diagonal blends, and low-speed stride. |
| Run / jog | `██████████` **8/8** | `Rifle_Jog`. Foot contact through acceleration and pace changes. |
| Sprint | `██████████` **8/8** | `Rifle_Sprint`. Stride at speed and transitions into braking and jumping. |
| Tactical sprint | `██████████` **1/1** | `Rifle_Tactical` · `Anim_ZP_TPP_ARMike4_TacSprintFwd_001.fbx`. Forward loop. Check entry and exit blends. |
| Slide | `██████████` **1/1** | `Rifle_Slide` · `Anim_ZP_TPP_ARMike4_Slide_RM_001.fbx`. Selected when loadout slides are enabled. Check steering, ground contact, and cancels. |
| Standing turn left | `██████████` **1/1** | `Rifle_TurnLeft_90` · `Anim_ZP_TPP_ARMike4_Turn90Left_RM_001.fbx`. Foot plant and final facing. |
| Standing turn right | `██████████` **1/1** | `Rifle_TurnRight_90` · `Anim_ZP_TPP_ARMike4_Turn90Right_RM_001.fbx`. Foot plant and final facing. |
| Standing hip-fire idle | `██████████` **1/1** | `Rifle_Idle_Hipfire`. Hand and weapon alignment. |
| Standing ADS idle | `██████████` **1/1** | `Rifle_Idle_ADS`. Sight and shoulder alignment. |
| ADS walk | `██████████` **8/8** | `Rifle_ADS_Walk`. Aim stability while changing direction. |

#### Crouch

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Crouch idle | `██████████` **1/1** | `Rifle_Crouch_Idle`. Stable stance and planted feet. |
| Crouch walk | `██████████` **8/8** | `Rifle_Crouch_Walk`. Low-speed stride and diagonal transitions. |
| Crouch entry | `██████████` **1/1** | `Rifle_Crouch_Entry` · `Anim_ZP_TPP_ARMike4_CrouchEntry_001.fbx`. Continuous pose and height during the blend. |
| Crouch exit | `██████████` **1/1** | `Rifle_Crouch_Exit` · `Anim_ZP_TPP_ARMike4_CrouchExit_001.fbx`. Clearance and continuity on standing. |
| Crouched turn left | `██████████` **1/1** | `Rifle_Crouch_TurnLeft_90` · `Rifle_Crouch_TurnLeft_90.fbx`. Planted foot and stance height. |
| Crouched turn right | `██████████` **1/1** | `Rifle_Crouch_TurnRight_90` · `Rifle_Crouch_TurnRight_90.fbx`. Planted foot and stance height. |

#### Prone

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Prone idle | `██████████` **1/1** | `Rifle_ProneIdle` · `Anim_ZP_TPP_ARMike4_ProneIdle_001.fbx`. Ground and weapon clearance. |
| Prone crawl | `██████████` **8/8** | `Rifle_ProneCrawl`. Loop seams and ground contact in each direction. |
| Stand to prone | `██████████` **1/1** | `Rifle_StandToProne` · `Anim_ZP_TPP_ARMike4_StandToProne_RM_001.fbx`. Hand and knee contact. |
| Prone to stand | `██████████` **1/1** | `Rifle_ProneToStand` · `Anim_ZP_TPP_ARMike4_ProneToStand_RM_001.fbx`. Overhead clearance and foot placement. |
| Crouch to prone | `██████████` **1/1** | `Rifle_CrouchToProne` · `Anim_ZP_TPP_Rifle_CrouchToProne_001.fbx`. Elbow and knee contact. |
| Prone to crouch | `██████████` **1/1** | `Rifle_ProneToCrouch` · `Anim_ZP_TPP_Rifle_ProneToCrouch_001.fbx`. Clearance and continuity into crouch locomotion. |

#### Jump and landing

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Heavy landing | `██████████` **1/1** | `Rifle_HardLand` · `Anim_ZP_TPP_Rifle_HardLand_001.fbx`. Impact pose and recovery into locomotion. |
| Jump, fall, and touchdown | `██████████` **1/1** | `Rifle_Jump_Flight` · `Anim_ZP_TPP_ARMike4_Jump_001.fbx`. One phase-driven take. Review timing against flight and ground contact. |

#### Vault, mantle, and ledge traversal

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Low vault | `██████████` **1/1** | `Rifle_VaultLow` · `Anim_ZP_TPP_ARMike4_VaultLow_RM_001.fbx`. Supporting hand and trailing foot clearance. |
| Vault | `██████████` **1/1** | `Rifle_Vault` · `Anim_ZP_TPP_ARMike4_Vault_RM_001.fbx`. Clearance on both sides of the obstacle. |
| Mantle | `██████████` **1/1** | `Rifle_Mantle` · `Anim_ZP_TPP_ARMike4_Mantle_RM_001.fbx`. Hand plant and foot placement on top. |
| High mantle | `██████████` **1/1** | `Rifle_MantleHigh` · `Anim_ZP_TPP_ARMike4_MantleHigh_RM_001.fbx`. Reach, knee clearance, and hand release. |
| Ledge catch | `██████████` **1/1** | `Unarmed_Grab` · `Anim_ZP_TPP_LedgeCatch_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Ledge hang | `██████████` **1/1** | `Unarmed_Hang` · `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy left | `██████████` **1/1** | `Unarmed_ShimmyL` · `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy right | `██████████` **1/1** | `Unarmed_ShimmyR` · `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Climb from hang | `██████████` **1/1** | `Unarmed_Climb` · `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Drop from ledge | `██████████` **1/1** | Reuses `Rifle_Jump_Flight` after release. Check hand release, fall entry, and landing. |

#### Handling and weapon motion

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Raise to aim | `██████████` **1/1** | `Rifle_ADSIn` · `Anim_ZP_TPP_ARMike4_ADSIn_001.fbx`. Check grip and timing. |
| Lower from aim | `██████████` **1/1** | `Rifle_ADSOut` · `Anim_ZP_TPP_ARMike4_ADSOut_001.fbx`. Check grip and timing. |
| Equip | `██████████` **1/1** | `Rifle_Equip` · `Anim_ZP_TPP_ARMike4_Equip_Upper_001.fbx`. Check grip and timing. |
| First raise | `██████████` **1/1** | `Rifle_RaiseFirst` · `Anim_ZP_TPP_ARMike4_RaiseFirst_Upper_001.fbx`. Check grip and timing. |
| Inspect | `██████████` **1/1** | `Rifle_Inspect` · `Anim_ZP_TPP_ARMike4_Inspect_Upper_001.fbx`. Check grip and timing. |
| Melee | `██████████` **1/1** | `Rifle_Melee` · `Anim_ZP_TPP_ARMike4_Melee_Upper_001.fbx`. Check grip and timing. |
| Hip fire | `██████████` **1/1** | `Rifle_HipFire` · `Anim_ZP_TPP_ARMike4_HipFire_Upper_001.fbx`. Check grip and timing. |
| ADS fire | `██████████` **1/1** | `Rifle_ADSFire` · `Anim_ZP_TPP_ARMike4_ADSFire_Upper_001.fbx`. Check grip and timing. |
| Reload | `██████████` **1/1** | `Rifle_Reload` · `Anim_ZP_TPP_ARMike4_Reload_Upper_001.fbx`. Check grip and timing. |
| Empty reload | `██████████` **1/1** | `Rifle_ReloadEmpty` · `Anim_ZP_TPP_ARMike4_ReloadEmpty_Upper_001.fbx`. Check grip and timing. |
| Fast reload | `██████████` **1/1** | `Rifle_ReloadFast` · `Anim_ZP_TPP_ARMike4_ReloadFast_Upper_001.fbx`. Check grip and timing. |
| Fast empty reload | `██████████` **1/1** | `Rifle_ReloadEmptyFast` · `Anim_ZP_TPP_ARMike4_ReloadEmptyFast_Upper_001.fbx`. Check grip and timing. |
| Weapon prop rest | Static | `Rest` has no motion clip. |
| Weapon prop fire | `██████████` **1/1** | `Fire` · `Rifle.fbx`. Verify synchronization with the body animation. |
| Weapon prop reload | `██████████` **1/1** | `Reload` · `Rifle.fbx`. Verify synchronization with the body animation. |

### Armed — shotgun

#### Standing movement and slide

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Walk | `██████████` **8/8** | `Rifle_Walk`. Uses rifle body movement. Foot sliding, diagonal blends, and low-speed stride. |
| Run / jog | `██████████` **8/8** | `Rifle_Jog`. Uses rifle body movement. Foot contact through acceleration and pace changes. |
| Sprint | `██████████` **8/8** | `Rifle_Sprint`. Uses rifle body movement. Stride at speed and transitions into braking and jumping. |
| Tactical sprint | `██████████` **1/1** | `Rifle_Tactical` · `Anim_ZP_TPP_ARMike4_TacSprintFwd_001.fbx`. Uses rifle body movement. Forward loop. Check entry and exit blends. |
| Slide | `██████████` **1/1** | `Rifle_Slide` · `Anim_ZP_TPP_ARMike4_Slide_RM_001.fbx`. Uses rifle body movement. Selected when loadout slides are enabled. Check steering, ground contact, and cancels. |
| Standing turn left | `██████████` **1/1** | `Rifle_TurnLeft_90` · `Anim_ZP_TPP_ARMike4_Turn90Left_RM_001.fbx`. Uses rifle body movement. Foot plant and final facing. |
| Standing turn right | `██████████` **1/1** | `Rifle_TurnRight_90` · `Anim_ZP_TPP_ARMike4_Turn90Right_RM_001.fbx`. Uses rifle body movement. Foot plant and final facing. |
| Standing hip-fire idle | `██████████` **1/1** | `Rifle_Idle_Hipfire`. Uses rifle body movement. Hand and weapon alignment. |
| Standing ADS idle | `██████████` **1/1** | `Rifle_Idle_ADS`. Uses rifle body movement. Sight and shoulder alignment. |
| ADS walk | `██████████` **8/8** | `Rifle_ADS_Walk`. Uses rifle body movement. Aim stability while changing direction. |

#### Crouch

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Crouch idle | `██████████` **1/1** | `Rifle_Crouch_Idle`. Uses rifle body movement. Stable stance and planted feet. |
| Crouch walk | `██████████` **8/8** | `Rifle_Crouch_Walk`. Uses rifle body movement. Low-speed stride and diagonal transitions. |
| Crouch entry | `██████████` **1/1** | `Rifle_Crouch_Entry` · `Anim_ZP_TPP_ARMike4_CrouchEntry_001.fbx`. Uses rifle body movement. Continuous pose and height during the blend. |
| Crouch exit | `██████████` **1/1** | `Rifle_Crouch_Exit` · `Anim_ZP_TPP_ARMike4_CrouchExit_001.fbx`. Uses rifle body movement. Clearance and continuity on standing. |
| Crouched turn left | `██████████` **1/1** | `Rifle_Crouch_TurnLeft_90` · `Rifle_Crouch_TurnLeft_90.fbx`. Uses rifle body movement. Planted foot and stance height. |
| Crouched turn right | `██████████` **1/1** | `Rifle_Crouch_TurnRight_90` · `Rifle_Crouch_TurnRight_90.fbx`. Uses rifle body movement. Planted foot and stance height. |

#### Prone

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Prone idle | `██████████` **1/1** | `Rifle_ProneIdle` · `Anim_ZP_TPP_ARMike4_ProneIdle_001.fbx`. Uses rifle body movement. Ground and weapon clearance. |
| Prone crawl | `██████████` **8/8** | `Rifle_ProneCrawl`. Uses rifle body movement. Loop seams and ground contact in each direction. |
| Stand to prone | `██████████` **1/1** | `Rifle_StandToProne` · `Anim_ZP_TPP_ARMike4_StandToProne_RM_001.fbx`. Uses rifle body movement. Hand and knee contact. |
| Prone to stand | `██████████` **1/1** | `Rifle_ProneToStand` · `Anim_ZP_TPP_ARMike4_ProneToStand_RM_001.fbx`. Uses rifle body movement. Overhead clearance and foot placement. |
| Crouch to prone | `██████████` **1/1** | `Rifle_CrouchToProne` · `Anim_ZP_TPP_Rifle_CrouchToProne_001.fbx`. Uses rifle body movement. Elbow and knee contact. |
| Prone to crouch | `██████████` **1/1** | `Rifle_ProneToCrouch` · `Anim_ZP_TPP_Rifle_ProneToCrouch_001.fbx`. Uses rifle body movement. Clearance and continuity into crouch locomotion. |

#### Jump and landing

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Heavy landing | `██████████` **1/1** | `Rifle_HardLand` · `Anim_ZP_TPP_Rifle_HardLand_001.fbx`. Uses rifle body movement. Impact pose and recovery into locomotion. |
| Jump, fall, and touchdown | `██████████` **1/1** | `Rifle_Jump_Flight` · `Anim_ZP_TPP_ARMike4_Jump_001.fbx`. Uses rifle body movement. One phase-driven take. Review timing against flight and ground contact. |

#### Vault, mantle, and ledge traversal

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Low vault | `██████████` **1/1** | `Rifle_VaultLow` · `Anim_ZP_TPP_ARMike4_VaultLow_RM_001.fbx`. Uses rifle body movement. Supporting hand and trailing foot clearance. |
| Vault | `██████████` **1/1** | `Rifle_Vault` · `Anim_ZP_TPP_ARMike4_Vault_RM_001.fbx`. Uses rifle body movement. Clearance on both sides of the obstacle. |
| Mantle | `██████████` **1/1** | `Rifle_Mantle` · `Anim_ZP_TPP_ARMike4_Mantle_RM_001.fbx`. Uses rifle body movement. Hand plant and foot placement on top. |
| High mantle | `██████████` **1/1** | `Rifle_MantleHigh` · `Anim_ZP_TPP_ARMike4_MantleHigh_RM_001.fbx`. Uses rifle body movement. Reach, knee clearance, and hand release. |
| Ledge catch | `██████████` **1/1** | `Unarmed_Grab` · `Anim_ZP_TPP_LedgeCatch_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Ledge hang | `██████████` **1/1** | `Unarmed_Hang` · `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy left | `██████████` **1/1** | `Unarmed_ShimmyL` · `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Shimmy right | `██████████` **1/1** | `Unarmed_ShimmyR` · `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Climb from hang | `██████████` **1/1** | `Unarmed_Climb` · `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx`. Shared ledge motion. Review hand contact and the exit blend. |
| Drop from ledge | `██████████` **1/1** | Reuses `Rifle_Jump_Flight` after release. Check hand release, fall entry, and landing. |

#### Handling and weapon motion

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Raise to aim | `██████████` **1/1** | `Shotgun_ADSIn` · `Anim_ZP_TPP_ARMike4_ADSIn_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| Lower from aim | `██████████` **1/1** | `Shotgun_ADSOut` · `Anim_ZP_TPP_ARMike4_ADSOut_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| Equip | `██████████` **1/1** | `Shotgun_Equip` · `Anim_ZP_TPP_ARMike4_Equip_Upper_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| First raise | `██████████` **1/1** | `Shotgun_RaiseFirst` · `Anim_ZP_TPP_Akita_RaiseFirst_001.fbx`. Check grip and timing. |
| Inspect | `██████████` **1/1** | `Shotgun_Inspect` · `Anim_ZP_TPP_ARMike4_Inspect_Upper_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| Melee | `██████████` **1/1** | `Shotgun_Melee` · `Anim_ZP_TPP_ARMike4_Melee_Upper_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| Hip fire | `██████████` **1/1** | `Shotgun_HipFire` · `Anim_ZP_TPP_ARMike4_HipFire_Upper_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| ADS fire | `██████████` **1/1** | `Shotgun_ADSFire` · `Anim_ZP_TPP_ARMike4_ADSFire_Upper_001.fbx`. Reuses rifle body motion. Check grip and timing. |
| Reload | `██████████` **1/1** | `Shotgun_Reload` · `Anim_ZP_TPP_Akita_Reload_001.fbx`. Check grip and timing. |
| Empty reload | `██████████` **1/1** | `Shotgun_ReloadEmpty` · `Anim_ZP_TPP_Akita_ReloadEmpty_001.fbx`. Check grip and timing. |
| Fast reload | `██████████` **1/1** | `Shotgun_ReloadFast` · `Anim_ZP_TPP_Akita_ReloadFast_001.fbx`. Check grip and timing. |
| Fast empty reload | `██████████` **1/1** | `Shotgun_ReloadEmptyFast` · `Anim_ZP_TPP_Akita_ReloadEmptyFast_001.fbx`. Check grip and timing. |
| Weapon prop rest | Static | `Rest` has no motion clip. |
| Weapon prop fire | `██████████` **1/1** | `Fire` · `Shotgun.fbx`. Verify synchronization with the body animation. |
| Weapon prop reload | `██████████` **1/1** | `Reload` · `Shotgun.fbx`. Verify synchronization with the body animation. |

### Dolphin dive

**Clip integration** · `██████████` **3/3** dive-to-prone animations integrated into Unity.

**Source location provided** · `G:\COD Assets`.

| Animation | Wiring progress | Unity clip | Animator state |
| --- | --- | --- | --- |
| Unarmed dive to prone | `██████████` **1/1** | `Anim_ZP_TPP_Loco_DiveToProne_Fwd_Unarmed_Adapted_RM_001.fbx` | `Unarmed_DiveToProne` |
| Rifle dive to prone (Mike4) | `██████████` **1/1** | `Anim_ZP_TPP_ARMike4_DiveToProne_RM_001.fbx` | `Rifle_DiveToProne` |
| Pistol dive to prone (Paris30) | `██████████` **1/1** | `Anim_ZP_TPP_PistolParis30_DiveToProne_RM_001.fbx` | `Pistol_DiveToProne` |

The three clips serve one forward dive action. Shotgun uses Mike4's clip. Directional dodge rolls are tracked separately. Touchdown contact and the blend into prone still need visual review for each clip.

### Shared animations

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| Start forward | `██████████` **1/1** | `Start_Fwd` · `Anim_ZP_TPP_Start_Fwd_001.fbx`. Foot contact and the transition back to the gait. |
| Start right | `██████████` **1/1** | `Start_R` · `Anim_ZP_TPP_Start_R_001.fbx`. Foot contact and the transition back to the gait. |
| Start backward | `██████████` **1/1** | `Start_Back` · `Anim_ZP_TPP_Start_Back_001.fbx`. Foot contact and the transition back to the gait. |
| Start left | `██████████` **1/1** | `Start_L` · `Anim_ZP_TPP_Start_L_001.fbx`. Foot contact and the transition back to the gait. |
| Stop forward | `██████████` **1/1** | `Stop_Fwd` · `Anim_ZP_TPP_Stop_Fwd_001.fbx`. Foot contact and the transition back to the gait. |
| Stop right | `██████████` **1/1** | `Stop_R` · `Anim_ZP_TPP_Stop_R_001.fbx`. Foot contact and the transition back to the gait. |
| Stop backward | `██████████` **1/1** | `Stop_Back` · `Anim_ZP_TPP_Stop_Back_001.fbx`. Foot contact and the transition back to the gait. |
| Stop left | `██████████` **1/1** | `Stop_L` · `Anim_ZP_TPP_Stop_L_001.fbx`. Foot contact and the transition back to the gait. |
| Reverse forward | `██████████` **1/1** | `Reverse_Fwd` · `Anim_ZP_TPP_Reverse_Fwd_001.fbx`. Foot contact and the transition back to the gait. |
| Reverse right | `██████████` **1/1** | `Reverse_R` · `Anim_ZP_TPP_Reverse_R_001.fbx`. Foot contact and the transition back to the gait. |
| Reverse backward | `██████████` **1/1** | `Reverse_Back` · `Anim_ZP_TPP_Reverse_Back_001.fbx`. Foot contact and the transition back to the gait. |
| Reverse left | `██████████` **1/1** | `Reverse_L` · `Anim_ZP_TPP_Reverse_L_001.fbx`. Foot contact and the transition back to the gait. |
| 180° pivot left | `██████████` **1/1** | `Pivot180Left` · `Anim_ZP_TPP_Pivot180Left_001.fbx`. Review contacts and the exit blend. |
| 180° pivot right | `██████████` **1/1** | `Pivot180Right` · `Anim_ZP_TPP_Pivot180Right_001.fbx`. Review contacts and the exit blend. |
| Shared slide | `██████████` **1/1** | `RunningSlide4UE5` · `RunningSlide4UE5.fbx`. Shared slide when loadout slides are disabled. Check entry and cancels. |
| Forward roll | `██████████` **1/1** | `DiveRoll_F` · `DiveRoll_F.fbx`. Review contacts and the exit blend. |
| Backward roll | `██████████` **1/1** | `DiveRoll_B` · `DiveRoll_B.fbx`. Review contacts and the exit blend. |
| Left roll | `██████████` **1/1** | `DiveRoll_L` · `DiveRoll_L.fbx`. Review contacts and the exit blend. |
| Right roll | `██████████` **1/1** | `DiveRoll_R` · `DiveRoll_R.fbx`. Review contacts and the exit blend. |
| Ledge catch | `██████████` **1/1** | `Unarmed_Grab` · `Anim_ZP_TPP_LedgeCatch_001.fbx`. Review contacts and the exit blend. |
| Ledge hang | `██████████` **1/1** | `Unarmed_Hang` · `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx`. Review contacts and the exit blend. |
| Shimmy left | `██████████` **1/1** | `Unarmed_ShimmyL` · `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx`. Review contacts and the exit blend. |
| Shimmy right | `██████████` **1/1** | `Unarmed_ShimmyR` · `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx`. Review contacts and the exit blend. |
| Climb from hang | `██████████` **1/1** | `Unarmed_Climb` · `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx`. Review contacts and the exit blend. |

Additional serialized states are listed below. A binding confirms a motion exists on the state. Gameplay selection and visual polish need separate confirmation.

### Additional Animator states

| Animation | Wiring progress | State and remaining review |
| --- | --- | --- |
| AM_Shotgun_Fire | `██████████` **1/1** | `AM_Shotgun_Fire` · `AM_Shotgun_Fire.fbx`. Check whether current gameplay selects this state. |
| Climb | `██████████` **1/1** | `Climb` · `Ledge_Climb.fbx`. Check whether current gameplay selects this state. |
| Grab | `██████████` **1/1** | `Grab` · `Ledge_Grab.fbx`. Check whether current gameplay selects this state. |
| Hang | `██████████` **1/1** | `Hang` · `Ledge_Hang.fbx`. Check whether current gameplay selects this state. |
| Heavy | `██████████` **1/1** | `Heavy` · `Heavy_Land.fbx`. Check whether current gameplay selects this state. |
| Mantle | `██████████` **1/1** | `Mantle` · `Mantle.fbx`. Check whether current gameplay selects this state. |
| Pistol | `██████████` **1/1** | `Pistol` · `Pistol_Jump_RecoveryAdditive.fbx`. Check whether current gameplay selects this state. |
| Pistol_Crouch_Walk_Bwd | `██████████` **1/1** | `Pistol_Crouch_Walk_Bwd` · `Pistol_Crouch_Walk_Bwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Crouch_Walk_Fwd | `██████████` **1/1** | `Pistol_Crouch_Walk_Fwd` · `Pistol_Crouch_Walk_Fwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Crouch_Walk_Left | `██████████` **1/1** | `Pistol_Crouch_Walk_Left` · `Pistol_Crouch_Walk_Left.fbx`. Check whether current gameplay selects this state. |
| Pistol_Crouch_Walk_Right | `██████████` **1/1** | `Pistol_Crouch_Walk_Right` · `Pistol_Crouch_Walk_Right.fbx`. Check whether current gameplay selects this state. |
| Pistol_Fire | `██████████` **1/1** | `Pistol_Fire` · `Pistol_Fire.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jog_Bwd | `██████████` **1/1** | `Pistol_Jog_Bwd` · `Pistol_Jog_Bwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jog_Fwd | `██████████` **1/1** | `Pistol_Jog_Fwd` · `Pistol_Jog_Fwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jog_Left | `██████████` **1/1** | `Pistol_Jog_Left` · `Pistol_Jog_Left.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jog_Right | `██████████` **1/1** | `Pistol_Jog_Right` · `Pistol_Jog_Right.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jump_Apex | `██████████` **1/1** | `Pistol_Jump_Apex` · `Pistol_Jump_Apex.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jump_Fall_Land | `██████████` **1/1** | `Pistol_Jump_Fall_Land` · `Pistol_Jump_Fall_Land.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jump_Fall_Loop | `██████████` **1/1** | `Pistol_Jump_Fall_Loop` · `Pistol_Jump_Fall_Loop.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jump_Start | `██████████` **1/1** | `Pistol_Jump_Start` · `Pistol_Jump_Start.fbx`. Check whether current gameplay selects this state. |
| Pistol_Jump_Start_Loop | `██████████` **1/1** | `Pistol_Jump_Start_Loop` · `Pistol_Jump_Start_Loop.fbx`. Check whether current gameplay selects this state. |
| Standing movement blend | `██████████` **3/3** | `Pistol_Move`. Walk, run, and sprint blend trees. Check both gait transitions. |
| Pistol_Walk_Bwd | `██████████` **1/1** | `Pistol_Walk_Bwd` · `Pistol_Walk_Bwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Walk_Fwd | `██████████` **1/1** | `Pistol_Walk_Fwd` · `Pistol_Walk_Fwd.fbx`. Check whether current gameplay selects this state. |
| Pistol_Walk_Left | `██████████` **1/1** | `Pistol_Walk_Left` · `Pistol_Walk_Left.fbx`. Check whether current gameplay selects this state. |
| Pistol_Walk_Right | `██████████` **1/1** | `Pistol_Walk_Right` · `Pistol_Walk_Right.fbx`. Check whether current gameplay selects this state. |
| Rifle | `██████████` **1/1** | `Rifle` · `Rifle_Jump_RecoveryAdditive.fbx`. Check whether current gameplay selects this state. |
| Rifle_Crouch_Walk_Bwd | `██████████` **1/1** | `Rifle_Crouch_Walk_Bwd` · `Rifle_Crouch_Walk_Bwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Crouch_Walk_Fwd | `██████████` **1/1** | `Rifle_Crouch_Walk_Fwd` · `Rifle_Crouch_Walk_Fwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Crouch_Walk_Left | `██████████` **1/1** | `Rifle_Crouch_Walk_Left` · `Rifle_Crouch_Walk_Left.fbx`. Check whether current gameplay selects this state. |
| Rifle_Crouch_Walk_Right | `██████████` **1/1** | `Rifle_Crouch_Walk_Right` · `Rifle_Crouch_Walk_Right.fbx`. Check whether current gameplay selects this state. |
| Rifle_Fire | `██████████` **1/1** | `Rifle_Fire` · `Rifle_Fire.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jog_Bwd | `██████████` **1/1** | `Rifle_Jog_Bwd` · `Rifle_Jog_Bwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jog_Fwd | `██████████` **1/1** | `Rifle_Jog_Fwd` · `Rifle_Jog_Fwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jog_Left | `██████████` **1/1** | `Rifle_Jog_Left` · `Rifle_Jog_Left.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jog_Right | `██████████` **1/1** | `Rifle_Jog_Right` · `Rifle_Jog_Right.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jump_Apex | `██████████` **1/1** | `Rifle_Jump_Apex` · `Rifle_Jump_Apex.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jump_Fall_Land | `██████████` **1/1** | `Rifle_Jump_Fall_Land` · `Rifle_Jump_Fall_Land.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jump_Fall_Loop | `██████████` **1/1** | `Rifle_Jump_Fall_Loop` · `Rifle_Jump_Fall_Loop.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jump_Start | `██████████` **1/1** | `Rifle_Jump_Start` · `Rifle_Jump_Start.fbx`. Check whether current gameplay selects this state. |
| Rifle_Jump_Start_Loop | `██████████` **1/1** | `Rifle_Jump_Start_Loop` · `Rifle_Jump_Start_Loop.fbx`. Check whether current gameplay selects this state. |
| Standing movement blend | `██████████` **3/3** | `Rifle_Move`. Walk, run, and sprint blend trees. Check both gait transitions. |
| Rifle_Walk_Bwd | `██████████` **1/1** | `Rifle_Walk_Bwd` · `Rifle_Walk_Bwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Walk_Fwd | `██████████` **1/1** | `Rifle_Walk_Fwd` · `Rifle_Walk_Fwd.fbx`. Check whether current gameplay selects this state. |
| Rifle_Walk_Left | `██████████` **1/1** | `Rifle_Walk_Left` · `Rifle_Walk_Left.fbx`. Check whether current gameplay selects this state. |
| Rifle_Walk_Right | `██████████` **1/1** | `Rifle_Walk_Right` · `Rifle_Walk_Right.fbx`. Check whether current gameplay selects this state. |
| Soft | `██████████` **1/1** | `Soft` · `Light_Land.fbx`. Check whether current gameplay selects this state. |
| Tactical | `██████████` **1/1** | `Tactical` · `Sprint_Tactical_Fwd.fbx`. Check whether current gameplay selects this state. |
| Unarmed | `██████████` **1/1** | `Unarmed` · `Unarmed_Jump_RecoveryAdditive.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Crouch_Walk_Bwd | `██████████` **1/1** | `Unarmed_Crouch_Walk_Bwd` · `Anim_ZP_TPP_Loco_CrouchWalk_Back_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Crouch_Walk_Fwd | `██████████` **1/1** | `Unarmed_Crouch_Walk_Fwd` · `Anim_ZP_TPP_Loco_CrouchWalk_Fwd_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Crouch_Walk_Left | `██████████` **1/1** | `Unarmed_Crouch_Walk_Left` · `Anim_ZP_TPP_Loco_CrouchWalk_L_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Crouch_Walk_Right | `██████████` **1/1** | `Unarmed_Crouch_Walk_Right` · `Anim_ZP_TPP_Loco_CrouchWalk_R_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jog_Bwd | `██████████` **1/1** | `Unarmed_Jog_Bwd` · `Anim_ZP_TPP_Loco_Run_Back_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jog_Fwd | `██████████` **1/1** | `Unarmed_Jog_Fwd` · `Anim_ZP_TPP_Loco_Run_Fwd_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jog_Left | `██████████` **1/1** | `Unarmed_Jog_Left` · `Anim_ZP_TPP_Loco_Run_L_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jog_Right | `██████████` **1/1** | `Unarmed_Jog_Right` · `Anim_ZP_TPP_Loco_Run_R_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Apex | `██████████` **1/1** | `Unarmed_Jump_Apex` · `Unarmed_Jump_Apex.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Fall_Land | `██████████` **1/1** | `Unarmed_Jump_Fall_Land` · `Unarmed_Jump_Fall_Land.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Fall_Loop | `██████████` **1/1** | `Unarmed_Jump_Fall_Loop` · `Unarmed_Jump_Fall_Loop.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Flight | `██████████` **1/1** | `Unarmed_Jump_Flight` · `Anim_ZP_TPP_Jump_Unarmed_Vertical_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Start | `██████████` **1/1** | `Unarmed_Jump_Start` · `Unarmed_Jump_Start.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Jump_Start_Loop | `██████████` **1/1** | `Unarmed_Jump_Start_Loop` · `Unarmed_Jump_Start_Loop.fbx`. Check whether current gameplay selects this state. |
| Standing movement blend | `██████████` **3/3** | `Unarmed_Move`. Walk, run, and sprint blend trees. Check both gait transitions. |
| Unarmed_Walk_Bwd | `██████████` **1/1** | `Unarmed_Walk_Bwd` · `Anim_ZP_TPP_Loco_Walk_Back_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Walk_Fwd | `██████████` **1/1** | `Unarmed_Walk_Fwd` · `Anim_ZP_TPP_Loco_Walk_Fwd_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Walk_Left | `██████████` **1/1** | `Unarmed_Walk_Left` · `Anim_ZP_TPP_Loco_Walk_L_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Unarmed_Walk_Right | `██████████` **1/1** | `Unarmed_Walk_Right` · `Anim_ZP_TPP_Loco_Walk_R_Unarmed_Blend_InPlace_001.fbx`. Check whether current gameplay selects this state. |
| Vault | `██████████` **1/1** | `Vault` · `Vault.fbx`. Check whether current gameplay selects this state. |

## How to read the status

| Stage | What is complete |
| --- | --- |
| **Current** | The current third-person body or weapon Animator references the asset. A referenced blend tree or state can still be unused by gameplay. |
| **Legacy** | An older character or arms controller references it, or the older rifle pose sampler loads it from Resources. |
| **Preview** | The unarmed preview Animator references it and the current gameplay controllers have no serialized reference to it. |
| **Available** | The file contains animation data. No reference was found in the audited controllers or the older rifle pose sampler. |

A stage describes integration. Visual completion still needs sign-off in game. The latest recorded third-person regression in `Logs/Editor.log` reports **162 checks passed**. Those checks cover selected state transitions, movement behavior, and pose constraints. This audit used that existing result and did not run Unity or review every clip visually.

## Movement and animation coverage

| Animation family | Progress in the current controller | What remains before visual sign-off |
| --- | --- | --- |
| Unarmed standing idle, walk, jog, sprint | Idle and eight-direction gait trees are wired. The motor feeds the blend from capsule travel. | Verify loop seams, diagonals, stride speed, and foot contact at each gait boundary. |
| Starts, stops, reversals | Four cardinal clips for each action are wired in the shared Footwork layer. Forward start, a moving reversal, and a back stop have regression coverage. Playback uses fixed action windows. | Check both lead feet, diagonal input, rapid reversals, and foot slip under braking. |
| Standing and crouched turns | Standing 90° turns and shared 180° pivots are wired. Crouched left and right turns have states. The regression includes a stationary 180° turn. | Check turn direction, final facing, foot contact, and interruption when movement resumes. |
| Rifle and pistol locomotion | Each has eight-direction walk, jog, sprint, ADS walk, crouch walk, and crawl trees, plus hip and ADS idle poses. Shotgun uses rifle locomotion. | Check stride and aim alignment across directions and gait changes for each loadout. |
| Tactical sprint | Forward tactical sprint is wired. Regressions cover activation, charge behavior, and a sprint-to-fire transition. | Verify the blend into and out of regular sprint, slide, and jump across loadouts. |
| Crouch | Idle, directional locomotion, entry, and exit are wired for unarmed, rifle, and pistol. | Check height and foot continuity during standing, crouching, and blocked stand attempts. |
| Prone and dive | Crawl trees, idle, and stance transitions are wired. Unarmed prone idle is generated from the stand-to-prone take, which also supplies the phase-driven exit. Regression covers dive, prone, blocked standing, and weapon alignment in prone. | Check reversing or interrupting transitions, dive touchdown, and crawl seams in every direction. |
| Jump, fall, and land | Unarmed uses phase-driven takeoff, air, and touchdown states. Rifle and pistol use phase-driven flight takes. The motor chooses heavy landing by impact. Regressions cover landing momentum, queued hops, and heavy-landing selection. | Review foot timing at takeoff and touchdown over different speeds, airtimes, and ledge drops. |
| Slide | Loadout slide states and slide exit blends are wired. Regressions check slide entry, steering-related controls, cancellation, and both slide/jump blend directions. | Check pose contact through the entry, steer, slope, cancel, and recovery cases on each rig. |
| Vault and mantle | Low vault, vault, and mantle variants are wired. The motor adjusts placement and body alignment to fit the obstacle. Regression checks selected clearances. | Review hand plants, trailing-foot clearance, and exit alignment across obstacle heights and widths. |
| Grab, hang, shimmy, climb, drop | Shared catch, hang, shimmy, and climb clips are wired. Drop returns to falling. Regression covers hanging with a drawn pistol, right shimmy, and dropping. | Check both shimmy directions, palm alignment at catch and climb, and drop transitions. |
| Rolls and other retained actions | The inventory shows which files still have serialized states and which are candidates. | Confirm player access and transitions before treating any retained state as a finished mechanic. |
| Aim offsets and upper-body actions | Aim trees and their pose samples are wired. Rifle and pistol have upper-body handling states. Shotgun has dedicated reload and first-raise takes and shares other long-gun motions. | Verify hand and weapon alignment across aim angles, locomotion, reload variants, and view modes. |
| First-person and older character clips | Current first-person presentation derives its arm pose from the third-person body. The old Animator setup and HK416 pose clips remain available. | Judge visibility, hand placement, and timing in the current first-person presentation during the same movement tests. |

For the core movement milestone, the open review is unarmed walk, jog, and sprint together with starts, stops, and reversals. In the movement test scene, compare the clip's stride against capsule travel and look for sliding on the planted foot through each transition.

## Per-asset inventory


**547 animation assets** | 382 current | 117 legacy | 0 preview | 48 available

Each row counts one source asset. An FBX can supply multiple takes or generated subclips. The binding column shows the serialized state or blend tree that references the asset. These references were matched through the Unity asset GUID. Counts describe the local working copy, including uncommitted assets.

Scope is animation-bearing FBXs and Unity .anim files under Assets. Blender work files and source exports outside Assets are outside this inventory. Standalone FBXs without curve nodes or audited Animator references are treated as model-only or empty exports.

### Assets/_Project/Art/Character

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `FP_Arms.fbx` | Legacy | FirstPersonArms — Idle |
| `Mixamo_RIG.fbx` | Available | — |

### Assets/_Project/Art/Character/Animations

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_Crouch_Idle.fbx` | Legacy | PlayerCharacter — Crouch |
| `Anim_Crouch_Walk.fbx` | Legacy | PlayerCharacter — Crouch |
| `Anim_Fall_Loop.fbx` | Legacy | PlayerCharacter — Fall Sets |
| `Anim_Idle.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Ledge_Climb.fbx` | Legacy | PlayerCharacter — LedgeClimb |
| `Anim_Ledge_Grab.fbx` | Legacy | PlayerCharacter — LedgeGrab |
| `Anim_Ledge_Hang.fbx` | Legacy | PlayerCharacter — Hang |
| `Anim_Mantle.fbx` | Legacy | PlayerCharacter — Mantle |
| `Anim_Run_Bwd.fbx` | Available | — |
| `Anim_Run_Fwd.fbx` | Available | — |
| `Anim_Run_Left.fbx` | Available | — |
| `Anim_Run_Right.fbx` | Available | — |
| `Anim_Slide.fbx` | Legacy | PlayerCharacter — Slide Sets |
| `Anim_Sprint_Bwd.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Fwd.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Left.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Right.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Tactical_Bwd.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Tactical_Fwd.fbx` | Legacy | PlayerCharacter — Locomotion, Tactical |
| `Anim_Sprint_Tactical_Left.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Sprint_Tactical_Right.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Vault.fbx` | Legacy | PlayerCharacter — Vault |
| `Anim_Walk_Bwd.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Walk_Bwd_Slow.fbx` | Available | — |
| `Anim_Walk_Fwd.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Walk_Left.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Walk_Left_RM.fbx` | Available | — |
| `Anim_Walk_Right.fbx` | Legacy | PlayerCharacter — Locomotion |
| `Anim_Walk_Right_RM.fbx` | Available | — |

### Assets/_Project/Art/Character/Animations/ZeroPoint

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_DiveRoll_B.fbx` | Legacy | PlayerCharacter — DiveB |
| `Anim_ZP_DiveRoll_F.fbx` | Legacy | PlayerCharacter — DiveF |
| `Anim_ZP_DiveRoll_L.fbx` | Legacy | PlayerCharacter — DiveL |
| `Anim_ZP_DiveRoll_R.fbx` | Legacy | PlayerCharacter — DiveR |
| `Anim_ZP_Pistol_Crouch_Entry.fbx` | Legacy | PlayerCharacter — Action Crouch_Entry |
| `Anim_ZP_Pistol_Crouch_Exit.fbx` | Legacy | PlayerCharacter — Action Crouch_Exit |
| `Anim_ZP_Pistol_Crouch_Idle.fbx` | Legacy | PlayerCharacter — TPS Crouch Pistol |
| `Anim_ZP_Pistol_Crouch_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnLeft_90 |
| `Anim_ZP_Pistol_Crouch_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnRight_90 |
| `Anim_ZP_Pistol_Crouch_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Pistol |
| `Anim_ZP_Pistol_Crouch_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Pistol |
| `Anim_ZP_Pistol_Crouch_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Crouch Pistol |
| `Anim_ZP_Pistol_Crouch_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Crouch Pistol |
| `Anim_ZP_Pistol_Equip.fbx` | Legacy | PlayerCharacter — Pistol |
| `Anim_ZP_Pistol_Idle.fbx` | Legacy | PlayerCharacter — Pistol_Idle, TPS Pistol |
| `Anim_ZP_Pistol_Jump_Apex.fbx` | Legacy | PlayerCharacter — Action Jump_Apex |
| `Anim_ZP_Pistol_Jump_Fall_Land.fbx` | Legacy | PlayerCharacter — Action Jump_Fall_Land |
| `Anim_ZP_Pistol_Jump_Fall_Loop.fbx` | Legacy | PlayerCharacter — Fall Sets |
| `Anim_ZP_Pistol_Jump_Start.fbx` | Legacy | PlayerCharacter — Action Jump_Start |
| `Anim_ZP_Pistol_Run_Bwd.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Run_Fwd.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Run_Left.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Run_Right.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action TurnLeft_90 |
| `Anim_ZP_Pistol_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action TurnRight_90 |
| `Anim_ZP_Pistol_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Pistol_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Pistol |
| `Anim_ZP_Rifle_Crouch_Entry.fbx` | Legacy | PlayerCharacter — Action Crouch_Entry |
| `Anim_ZP_Rifle_Crouch_Exit.fbx` | Legacy | PlayerCharacter — Action Crouch_Exit |
| `Anim_ZP_Rifle_Crouch_Idle.fbx` | Legacy | PlayerCharacter — TPS Crouch Rifle |
| `Anim_ZP_Rifle_Crouch_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnLeft_90 |
| `Anim_ZP_Rifle_Crouch_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnRight_90 |
| `Anim_ZP_Rifle_Crouch_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Rifle |
| `Anim_ZP_Rifle_Crouch_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Rifle |
| `Anim_ZP_Rifle_Crouch_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Crouch Rifle |
| `Anim_ZP_Rifle_Crouch_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Crouch Rifle |
| `Anim_ZP_Rifle_Equip.fbx` | Legacy | PlayerCharacter — Rifle |
| `Anim_ZP_Rifle_Idle.fbx` | Legacy | PlayerCharacter — Rifle_Idle, Shotgun_Idle, TPS Rifle |
| `Anim_ZP_Rifle_Jump_Apex.fbx` | Legacy | PlayerCharacter — Action Jump_Apex |
| `Anim_ZP_Rifle_Jump_Fall_Land.fbx` | Legacy | PlayerCharacter — Action Jump_Fall_Land |
| `Anim_ZP_Rifle_Jump_Fall_Loop.fbx` | Legacy | PlayerCharacter — Fall Sets |
| `Anim_ZP_Rifle_Jump_Start.fbx` | Legacy | PlayerCharacter — Action Jump_Start |
| `Anim_ZP_Rifle_Run_Bwd.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Run_Fwd.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Run_Left.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Run_Right.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action TurnLeft_90 |
| `Anim_ZP_Rifle_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action TurnRight_90 |
| `Anim_ZP_Rifle_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_Rifle_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Rifle |
| `Anim_ZP_RollBackward_Root.fbx` | Legacy | PlayerCharacter — RollB |
| `Anim_ZP_RollForward_Root.fbx` | Legacy | PlayerCharacter — RollF |
| `Anim_ZP_RollLeft_Root.fbx` | Legacy | PlayerCharacter — RollL |
| `Anim_ZP_RollRight_Root.fbx` | Legacy | PlayerCharacter — RollR |
| `Anim_ZP_Slide.fbx` | Legacy | PlayerCharacter — Slide Sets |
| `Anim_ZP_Unarmed_Crouch_Entry.fbx` | Legacy | PlayerCharacter — Action Crouch_Entry |
| `Anim_ZP_Unarmed_Crouch_Exit.fbx` | Legacy | PlayerCharacter — Action Crouch_Exit |
| `Anim_ZP_Unarmed_Crouch_Idle.fbx` | Legacy | PlayerCharacter — TPS Crouch Unarmed |
| `Anim_ZP_Unarmed_Crouch_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnLeft_90 |
| `Anim_ZP_Unarmed_Crouch_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action Crouch_TurnRight_90 |
| `Anim_ZP_Unarmed_Crouch_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Unarmed |
| `Anim_ZP_Unarmed_Crouch_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Crouch Unarmed |
| `Anim_ZP_Unarmed_Crouch_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Crouch Unarmed |
| `Anim_ZP_Unarmed_Crouch_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Crouch Unarmed |
| `Anim_ZP_Unarmed_Idle.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Jump_Apex.fbx` | Legacy | PlayerCharacter — Action Jump_Apex |
| `Anim_ZP_Unarmed_Jump_Fall_Land.fbx` | Legacy | PlayerCharacter — Action Jump_Fall_Land |
| `Anim_ZP_Unarmed_Jump_Fall_Loop.fbx` | Legacy | PlayerCharacter — Fall Sets |
| `Anim_ZP_Unarmed_Jump_Start.fbx` | Legacy | PlayerCharacter — Action Jump_Start |
| `Anim_ZP_Unarmed_Run_Bwd.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Run_Fwd.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Run_Left.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Run_Right.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_TurnLeft_90.fbx` | Legacy | PlayerCharacter — Action TurnLeft_90 |
| `Anim_ZP_Unarmed_TurnRight_90.fbx` | Legacy | PlayerCharacter — Action TurnRight_90 |
| `Anim_ZP_Unarmed_Walk_Bwd.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Walk_Fwd.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Walk_Left.fbx` | Legacy | PlayerCharacter — TPS Unarmed |
| `Anim_ZP_Unarmed_Walk_Right.fbx` | Legacy | PlayerCharacter — TPS Unarmed |

### Assets/_Project/Art/Character/Animations/ZeroPoint/Combat

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_076_MM_Pistol_Fire.fbx` | Legacy | PlayerCharacter — Pistol_Fire |
| `Anim_ZP_077_MM_Pistol_Reload.fbx` | Legacy | PlayerCharacter — Pistol_Reload |
| `Anim_ZP_150_MM_Rifle_Fire.fbx` | Legacy | PlayerCharacter — Rifle_Fire |
| `Anim_ZP_152_MM_Rifle_Reload.fbx` | Legacy | PlayerCharacter — Rifle_Reload |
| `Anim_ZP_178_AM_Shotgun_Fire.fbx` | Legacy | PlayerCharacter — Shotgun_Fire |
| `Anim_ZP_181_MM_Shotgun_Reload.fbx` | Legacy | PlayerCharacter — Shotgun_Reload |

### Assets/_Project/Art/Weapons/Resources/HK416

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_Aim_HK416.anim` | Legacy | Sampled by RifleHoldPose |
| `Anim_Fire_HK416.anim` | Legacy | Sampled by RifleHoldPose |
| `Anim_Ready_HK416.anim` | Legacy | Sampled by RifleHoldPose |
| `Anim_Reload_HK416_Normal.anim` | Legacy | Sampled by RifleHoldPose |
| `Anim_Reload_HK416_Tactical.anim` | Legacy | Sampled by RifleHoldPose |

### Assets/_Project/ThirdPerson/Actions

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Heavy_Land.fbx` | Current | Player — Heavy |
| `Light_Land.fbx` | Current | Player — Soft |
| `Pistol_Crouch_Entry.fbx` | Available | — |
| `Pistol_Crouch_Exit.fbx` | Available | — |
| `Pistol_Crouch_TurnLeft_90.fbx` | Current | Player — Pistol_Crouch_TurnLeft_90 |
| `Pistol_Crouch_TurnRight_90.fbx` | Current | Player — Pistol_Crouch_TurnRight_90 |
| `Pistol_Idle_ADS_AO_CC.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_CD.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_CD_45.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_CU.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_CU_45.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LBC.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LBD.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LBU.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LC.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LD.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_LU.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RBC.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RBD.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RBU.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RC.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RD.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Idle_ADS_AO_RU.fbx` | Current | Player — Pistol_Idle_ADS_Aim |
| `Pistol_Jump_Apex.fbx` | Current | Player — Pistol_Jump_Apex |
| `Pistol_Jump_Fall_Land.fbx` | Current | Player — Pistol_Jump_Fall_Land |
| `Pistol_Jump_RecoveryAdditive.fbx` | Current | Player — Pistol |
| `Pistol_Jump_Start_Loop.fbx` | Current | Player — Pistol_Jump_Start_Loop |
| `Pistol_Melee.fbx` | Available | — |
| `Pistol_TurnLeft_90.fbx` | Available | — |
| `Pistol_TurnRight_90.fbx` | Available | — |
| `Rifle_Crouch_Entry.fbx` | Available | — |
| `Rifle_Crouch_Exit.fbx` | Available | — |
| `Rifle_Crouch_Idle_AO_CC.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_CD.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_CU.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_LC.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_LD.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_LU.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_RC.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_RD.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_Idle_AO_RU.fbx` | Current | Player — Rifle_Crouch_Idle_Aim |
| `Rifle_Crouch_TurnLeft_90.fbx` | Current | Player — Rifle_Crouch_TurnLeft_90 |
| `Rifle_Crouch_TurnRight_90.fbx` | Current | Player — Rifle_Crouch_TurnRight_90 |
| `Rifle_Idle_ADS_AO_CC.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_CD.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_CU.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LBC.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LBD.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LBU.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LC.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LD.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_LU.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RBC.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RBD.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RBU.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RC.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RD.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_ADS_AO_RU.fbx` | Current | Player — Rifle_Idle_ADS_Aim |
| `Rifle_Idle_Hipfire_AO_CC.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_CD.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_CU.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LBC.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LBD.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LBU.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LC.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LD.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_LU.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RBC.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RBD.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RBU.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RC.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RD.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Idle_Hipfire_AO_RU.fbx` | Current | Player — Rifle_Idle_Hipfire_Aim |
| `Rifle_Jump_Apex.fbx` | Current | Player — Rifle_Jump_Apex |
| `Rifle_Jump_Fall_Land.fbx` | Current | Player — Rifle_Jump_Fall_Land |
| `Rifle_Jump_RecoveryAdditive.fbx` | Current | Player — Rifle |
| `Rifle_Jump_Start_Loop.fbx` | Current | Player — Rifle_Jump_Start_Loop |
| `Rifle_TurnLeft_90.fbx` | Available | — |
| `Rifle_TurnRight_90.fbx` | Available | — |
| `Unarmed_Crouch_Entry.fbx` | Available | — |
| `Unarmed_Crouch_Exit.fbx` | Available | — |
| `Unarmed_Crouch_TurnLeft_90.fbx` | Current | Player — Unarmed_Crouch_TurnLeft_90 |
| `Unarmed_Crouch_TurnRight_90.fbx` | Current | Player — Unarmed_Crouch_TurnRight_90 |
| `Unarmed_Idle_Ready_AO_CC.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_CD.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_CU.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_LC.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_LD.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_LU.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_RC.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_RD.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Idle_Ready_AO_RU.fbx` | Current | Player — Unarmed_Idle_Ready_Aim |
| `Unarmed_Jump_Apex.fbx` | Current | Player — Unarmed_Jump_Apex |
| `Unarmed_Jump_Fall_Land.fbx` | Current | Player — Unarmed_Jump_Fall_Land |
| `Unarmed_Jump_RecoveryAdditive.fbx` | Current | Player — Unarmed |
| `Unarmed_Jump_Start_Loop.fbx` | Current | Player — Unarmed_Jump_Start_Loop |
| `Unarmed_TurnLeft_90.fbx` | Current | Player — Unarmed_TurnLeft_90 |
| `Unarmed_TurnRight_90.fbx` | Current | Player — Unarmed_TurnRight_90 |

### Assets/_Project/ThirdPerson/Generated

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Unarmed_ProneIdle.anim` | Current | Player — Unarmed_ProneIdle |

### Assets/_Project/ThirdPerson/Pistol

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Pistol.fbx` | Current | Pistol — Fire, Reload |

### Assets/_Project/ThirdPerson/Player

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `AM_Shotgun_Fire.fbx` | Current | Player — AM_Shotgun_Fire |
| `DiveRoll_B.fbx` | Current | Player — DiveRoll_B |
| `DiveRoll_F.fbx` | Current | Player — DiveRoll_F |
| `DiveRoll_L.fbx` | Current | Player — DiveRoll_L |
| `DiveRoll_R.fbx` | Current | Player — DiveRoll_R |
| `Ledge_Climb.fbx` | Current | Player — Climb |
| `Ledge_Grab.fbx` | Current | Player — Grab |
| `Ledge_Hang.fbx` | Current | Player — Hang |
| `Mantle.fbx` | Current | Player — Mantle |
| `Pistol_Crouch_Idle.fbx` | Available | — |
| `Pistol_Crouch_Walk_Bwd.fbx` | Current | Player — Pistol_Crouch_Walk_Bwd |
| `Pistol_Crouch_Walk_Fwd.fbx` | Current | Player — Pistol_Crouch_Walk_Fwd |
| `Pistol_Crouch_Walk_Left.fbx` | Current | Player — Pistol_Crouch_Walk_Left |
| `Pistol_Crouch_Walk_Right.fbx` | Current | Player — Pistol_Crouch_Walk_Right |
| `Pistol_Fire.fbx` | Current | Player — Pistol_Fire |
| `Pistol_Idle_ADS.fbx` | Available | — |
| `Pistol_Idle_Hipfire.fbx` | Available | — |
| `Pistol_Jog_Bwd.fbx` | Current | Player — Pistol_Jog_Bwd |
| `Pistol_Jog_Fwd.fbx` | Current | Player — Pistol_Jog_Fwd |
| `Pistol_Jog_Left.fbx` | Current | Player — Pistol_Jog_Left |
| `Pistol_Jog_Right.fbx` | Current | Player — Pistol_Jog_Right |
| `Pistol_Jump_Fall_Loop.fbx` | Current | Player — Pistol_Jump_Fall_Loop |
| `Pistol_Jump_Start.fbx` | Current | Player — Pistol_Jump_Start |
| `Pistol_Reload.fbx` | Available | — |
| `Pistol_Walk_Bwd.fbx` | Current | Player — Pistol_Walk_Bwd |
| `Pistol_Walk_Fwd.fbx` | Current | Player — Pistol_Walk_Fwd |
| `Pistol_Walk_Left.fbx` | Current | Player — Pistol_Walk_Left |
| `Pistol_Walk_Right.fbx` | Current | Player — Pistol_Walk_Right |
| `Rifle_Crouch_Idle.fbx` | Available | — |
| `Rifle_Crouch_Walk_Bwd.fbx` | Current | Player — Rifle_Crouch_Walk_Bwd |
| `Rifle_Crouch_Walk_Fwd.fbx` | Current | Player — Rifle_Crouch_Walk_Fwd |
| `Rifle_Crouch_Walk_Left.fbx` | Current | Player — Rifle_Crouch_Walk_Left |
| `Rifle_Crouch_Walk_Right.fbx` | Current | Player — Rifle_Crouch_Walk_Right |
| `Rifle_Fire.fbx` | Current | Player — Rifle_Fire |
| `Rifle_Idle_ADS.fbx` | Available | — |
| `Rifle_Idle_Hipfire.fbx` | Available | — |
| `Rifle_Jog_Bwd.fbx` | Current | Player — Rifle_Jog_Bwd |
| `Rifle_Jog_Fwd.fbx` | Current | Player — Rifle_Jog_Fwd |
| `Rifle_Jog_Left.fbx` | Current | Player — Rifle_Jog_Left |
| `Rifle_Jog_Right.fbx` | Current | Player — Rifle_Jog_Right |
| `Rifle_Jump_Fall_Loop.fbx` | Current | Player — Rifle_Jump_Fall_Loop |
| `Rifle_Jump_Start.fbx` | Current | Player — Rifle_Jump_Start |
| `Rifle_Reload.fbx` | Available | — |
| `Rifle_Walk_Bwd.fbx` | Current | Player — Rifle_Walk_Bwd |
| `Rifle_Walk_Fwd.fbx` | Current | Player — Rifle_Walk_Fwd |
| `Rifle_Walk_Left.fbx` | Current | Player — Rifle_Walk_Left |
| `Rifle_Walk_Right.fbx` | Current | Player — Rifle_Walk_Right |
| `RunningSlide4UE5.fbx` | Current | Player — RunningSlide4UE5 |
| `Shotgun_Reload.fbx` | Available | — |
| `Sprint_Tactical_Fwd.fbx` | Current | Player — Tactical |
| `Unarmed_Crouch_Idle.fbx` | Available | — |
| `Unarmed_Crouch_Walk_Bwd.fbx` | Available | — |
| `Unarmed_Crouch_Walk_Fwd.fbx` | Available | — |
| `Unarmed_Crouch_Walk_Left.fbx` | Available | — |
| `Unarmed_Crouch_Walk_Right.fbx` | Available | — |
| `Unarmed_Idle_Ready.fbx` | Available | — |
| `Unarmed_Jog_Bwd.fbx` | Available | — |
| `Unarmed_Jog_Fwd.fbx` | Available | — |
| `Unarmed_Jog_Left.fbx` | Available | — |
| `Unarmed_Jog_Right.fbx` | Available | — |
| `Unarmed_Jump_Fall_Loop.fbx` | Current | Player — Unarmed_Jump_Fall_Loop |
| `Unarmed_Jump_Start.fbx` | Current | Player — Unarmed_Jump_Start |
| `Unarmed_Walk_Bwd.fbx` | Available | — |
| `Unarmed_Walk_Fwd.fbx` | Available | — |
| `Unarmed_Walk_Left.fbx` | Available | — |
| `Unarmed_Walk_Right.fbx` | Available | — |
| `Vault.fbx` | Current | Player — Vault |

### Assets/_Project/ThirdPerson/Rifle

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Rifle.fbx` | Current | Rifle — Fire, Reload |

### Assets/_Project/ThirdPerson/Shotgun

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Shotgun.fbx` | Current | Shotgun — Fire, Reload |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_RaiseFirst_Upper_001.fbx` | Current | Player — Rifle_RaiseFirst |
| `Anim_ZP_TPP_ARMike4_Reload_Upper_001.fbx` | Current | Player — Rifle_Reload |
| `Anim_ZP_TPP_ARMike4_ReloadEmpty_Upper_001.fbx` | Current | Player — Rifle_ReloadEmpty |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/ADS Walk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_ADSWalkBack_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkBackL_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkBackR_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkFwd_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkFwdL_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkFwdR_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkL_001.fbx` | Current | Player — Rifle_ADS_Walk |
| `Anim_ZP_TPP_ARMike4_ADSWalkR_001.fbx` | Current | Player — Rifle_ADS_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Actions

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_ADSFire_Upper_001.fbx` | Current | Player — Rifle_ADSFire, Shotgun_ADSFire |
| `Anim_ZP_TPP_ARMike4_ADSIdle_001.fbx` | Current | Player — Rifle_Idle_ADS |
| `Anim_ZP_TPP_ARMike4_ADSIn_001.fbx` | Current | Player — Rifle_ADSIn, Shotgun_ADSIn |
| `Anim_ZP_TPP_ARMike4_ADSOut_001.fbx` | Current | Player — Rifle_ADSOut, Shotgun_ADSOut |
| `Anim_ZP_TPP_ARMike4_CrouchEntry_001.fbx` | Current | Player — Rifle_Crouch_Entry |
| `Anim_ZP_TPP_ARMike4_CrouchExit_001.fbx` | Current | Player — Rifle_Crouch_Exit |
| `Anim_ZP_TPP_ARMike4_CrouchIdle_001.fbx` | Current | Player — Rifle_Crouch_Idle |
| `Anim_ZP_TPP_ARMike4_Equip_Upper_001.fbx` | Current | Player — Rifle_Equip, Shotgun_Equip |
| `Anim_ZP_TPP_ARMike4_HipFire_Upper_001.fbx` | Current | Player — Rifle_HipFire, Shotgun_HipFire |
| `Anim_ZP_TPP_ARMike4_Inspect_Upper_001.fbx` | Current | Player — Rifle_Inspect, Shotgun_Inspect |
| `Anim_ZP_TPP_ARMike4_Melee_Upper_001.fbx` | Current | Player — Rifle_Melee, Shotgun_Melee |
| `Anim_ZP_TPP_ARMike4_ProneIdle_001.fbx` | Current | Player — Rifle_ProneIdle |
| `Anim_ZP_TPP_ARMike4_ProneToStand_RM_001.fbx` | Current | Player — Rifle_ProneToStand |
| `Anim_ZP_TPP_ARMike4_ReloadEmptyFast_Upper_001.fbx` | Current | Player — Rifle_ReloadEmptyFast |
| `Anim_ZP_TPP_ARMike4_ReloadFast_Upper_001.fbx` | Current | Player — Rifle_ReloadFast |
| `Anim_ZP_TPP_ARMike4_StandIdle_001.fbx` | Current | Player — Rifle_Idle_Hipfire |
| `Anim_ZP_TPP_ARMike4_TacSprintFwd_001.fbx` | Current | Player — Rifle_Tactical |
| `Anim_ZP_TPP_ARMike4_Turn90Left_RM_001.fbx` | Current | Player — Rifle_TurnLeft_90 |
| `Anim_ZP_TPP_ARMike4_Turn90Right_RM_001.fbx` | Current | Player — Rifle_TurnRight_90 |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Movement/CrouchWalk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_Back_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_BackL_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_BackR_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_Fwd_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_FwdL_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_FwdR_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_L_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |
| `Anim_ZP_TPP_ARMike4_CrouchWalk_R_InPlace_001.fbx` | Current | Player — Rifle_Crouch_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Movement/ProneCrawl

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_Back_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_BackL_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_BackR_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_Fwd_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_FwdL_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_FwdR_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_L_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |
| `Anim_ZP_TPP_ARMike4_ProneCrawl_R_InPlace_001.fbx` | Current | Player — Rifle_ProneCrawl |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Movement/Run

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_Run_Back_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_BackL_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_BackR_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_Fwd_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_FwdL_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_FwdR_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_L_InPlace_001.fbx` | Current | Player — Rifle_Jog |
| `Anim_ZP_TPP_ARMike4_Run_R_InPlace_001.fbx` | Current | Player — Rifle_Jog |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Movement/Walk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_Walk_Back_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_BackL_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_BackR_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_Fwd_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_FwdL_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_FwdR_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_L_InPlace_001.fbx` | Current | Player — Rifle_Walk |
| `Anim_ZP_TPP_ARMike4_Walk_R_InPlace_001.fbx` | Current | Player — Rifle_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Sprint

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_SprintBack_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintBackL_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintBackR_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintFwd_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintFwdL_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintFwdR_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintL_001.fbx` | Current | Player — Rifle_Sprint |
| `Anim_ZP_TPP_ARMike4_SprintR_001.fbx` | Current | Player — Rifle_Sprint |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/AR Mike4/Traversal

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_ARMike4_DiveToProne_RM_001.fbx` | Current | Player — Rifle_DiveToProne |
| `Anim_ZP_TPP_ARMike4_Jump_001.fbx` | Current | Player — Rifle_Jump_Flight |
| `Anim_ZP_TPP_ARMike4_Mantle_RM_001.fbx` | Current | Player — Rifle_Mantle |
| `Anim_ZP_TPP_ARMike4_MantleHigh_RM_001.fbx` | Current | Player — Rifle_MantleHigh |
| `Anim_ZP_TPP_ARMike4_Slide_RM_001.fbx` | Current | Player — Rifle_Slide |
| `Anim_ZP_TPP_ARMike4_StandToProne_RM_001.fbx` | Current | Player — Rifle_StandToProne |
| `Anim_ZP_TPP_ARMike4_Vault_RM_001.fbx` | Current | Player — Rifle_Vault |
| `Anim_ZP_TPP_ARMike4_VaultLow_RM_001.fbx` | Current | Player — Rifle_VaultLow |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Melee

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Knife_Stab_Adapted_Upper_001.fbx` | Current | Player — Unarmed_Melee |
| `Anim_ZP_TPP_Prone_Strike_001.fbx` | Current | Player — Unarmed_ProneStrike |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_Reload_Upper_001.fbx` | Current | Player — Pistol_Reload |
| `Anim_ZP_TPP_PistolParis30_ReloadEmpty_Upper_001.fbx` | Current | Player — Pistol_ReloadEmpty |
| `Anim_ZP_TPP_PistolParis30_ReloadEmptyFast_Upper_001.fbx` | Current | Player — Pistol_ReloadEmptyFast |
| `Anim_ZP_TPP_PistolParis30_ReloadFast_Upper_001.fbx` | Current | Player — Pistol_ReloadFast |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/ADS Walk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_ADSWalkBack_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkBackL_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkBackR_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkFwd_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkFwdL_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkFwdR_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkL_001.fbx` | Current | Player — Pistol_ADS_Walk |
| `Anim_ZP_TPP_PistolParis30_ADSWalkR_001.fbx` | Current | Player — Pistol_ADS_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Actions

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_ADSFire_Upper_001.fbx` | Current | Player — Pistol_ADSFire |
| `Anim_ZP_TPP_PistolParis30_ADSIdle_001.fbx` | Current | Player — Pistol_Idle_ADS |
| `Anim_ZP_TPP_PistolParis30_ADSIn_001.fbx` | Current | Player — Pistol_ADSIn |
| `Anim_ZP_TPP_PistolParis30_ADSOut_001.fbx` | Current | Player — Pistol_ADSOut |
| `Anim_ZP_TPP_PistolParis30_CrouchEntry_001.fbx` | Current | Player — Pistol_Crouch_Entry |
| `Anim_ZP_TPP_PistolParis30_CrouchExit_001.fbx` | Current | Player — Pistol_Crouch_Exit |
| `Anim_ZP_TPP_PistolParis30_CrouchIdle_001.fbx` | Current | Player — Pistol_Crouch_Idle |
| `Anim_ZP_TPP_PistolParis30_Equip_Upper_001.fbx` | Current | Player — Pistol_Equip |
| `Anim_ZP_TPP_PistolParis30_HipFire_Upper_001.fbx` | Current | Player — Pistol_HipFire |
| `Anim_ZP_TPP_PistolParis30_Inspect_Upper_001.fbx` | Current | Player — Pistol_Inspect |
| `Anim_ZP_TPP_PistolParis30_Melee_Upper_001.fbx` | Current | Player — Pistol_Melee |
| `Anim_ZP_TPP_PistolParis30_ProneIdle_001.fbx` | Current | Player — Pistol_ProneIdle |
| `Anim_ZP_TPP_PistolParis30_ProneToStand_RM_001.fbx` | Current | Player — Pistol_ProneToStand |
| `Anim_ZP_TPP_PistolParis30_RaiseFirst_Upper_001.fbx` | Current | Player — Pistol_RaiseFirst |
| `Anim_ZP_TPP_PistolParis30_StandIdle_001.fbx` | Current | Player — Pistol_Idle_Hipfire |
| `Anim_ZP_TPP_PistolParis30_TacSprintFwd_001.fbx` | Current | Player — Pistol_Tactical |
| `Anim_ZP_TPP_PistolParis30_Turn90Left_RM_001.fbx` | Current | Player — Pistol_TurnLeft_90 |
| `Anim_ZP_TPP_PistolParis30_Turn90Right_RM_001.fbx` | Current | Player — Pistol_TurnRight_90 |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Movement/CrouchWalk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_Back_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_BackL_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_BackR_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_Fwd_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_FwdL_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_FwdR_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_L_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |
| `Anim_ZP_TPP_PistolParis30_CrouchWalk_R_InPlace_001.fbx` | Current | Player — Pistol_Crouch_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Movement/ProneCrawl

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_Back_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_BackL_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_BackR_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_Fwd_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_FwdL_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_FwdR_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_L_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |
| `Anim_ZP_TPP_PistolParis30_ProneCrawl_R_InPlace_001.fbx` | Current | Player — Pistol_ProneCrawl |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Movement/Run

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_Run_Back_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_BackL_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_BackR_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_Fwd_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_FwdL_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_FwdR_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_L_InPlace_001.fbx` | Current | Player — Pistol_Jog |
| `Anim_ZP_TPP_PistolParis30_Run_R_InPlace_001.fbx` | Current | Player — Pistol_Jog |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Movement/Walk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_Walk_Back_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_BackL_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_BackR_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_Fwd_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_FwdL_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_FwdR_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_L_InPlace_001.fbx` | Current | Player — Pistol_Walk |
| `Anim_ZP_TPP_PistolParis30_Walk_R_InPlace_001.fbx` | Current | Player — Pistol_Walk |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Sprint

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_SprintBack_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintBackL_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintBackR_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintFwd_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintFwdL_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintFwdR_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintL_001.fbx` | Current | Player — Pistol_Sprint |
| `Anim_ZP_TPP_PistolParis30_SprintR_001.fbx` | Current | Player — Pistol_Sprint |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Pistol Paris30/Traversal

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_PistolParis30_DiveToProne_RM_001.fbx` | Current | Player — Pistol_DiveToProne |
| `Anim_ZP_TPP_PistolParis30_Jump_001.fbx` | Current | Player — Pistol_Jump_Flight |
| `Anim_ZP_TPP_PistolParis30_Mantle_RM_001.fbx` | Current | Player — Pistol_Mantle |
| `Anim_ZP_TPP_PistolParis30_MantleHigh_RM_001.fbx` | Current | Player — Pistol_MantleHigh |
| `Anim_ZP_TPP_PistolParis30_Slide_RM_001.fbx` | Current | Player — Pistol_Slide |
| `Anim_ZP_TPP_PistolParis30_StandToProne_RM_001.fbx` | Current | Player — Pistol_StandToProne |
| `Anim_ZP_TPP_PistolParis30_Vault_RM_001.fbx` | Current | Player — Pistol_Vault |
| `Anim_ZP_TPP_PistolParis30_VaultLow_RM_001.fbx` | Current | Player — Pistol_VaultLow |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Transitions

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Akita_RaiseFirst_001.fbx` | Current | Player — Shotgun_RaiseFirst |
| `Anim_ZP_TPP_Akita_Reload_001.fbx` | Current | Player — Shotgun_Reload |
| `Anim_ZP_TPP_Akita_ReloadEmpty_001.fbx` | Current | Player — Shotgun_ReloadEmpty |
| `Anim_ZP_TPP_Akita_ReloadEmptyFast_001.fbx` | Current | Player — Shotgun_ReloadEmptyFast |
| `Anim_ZP_TPP_Akita_ReloadFast_001.fbx` | Current | Player — Shotgun_ReloadFast |
| `Anim_ZP_TPP_FreeIdle_001.fbx` | Current | Player — Unarmed_Idle_Ready |
| `Anim_ZP_TPP_LedgeCatch_001.fbx` | Current | Player — Unarmed_Grab |
| `Anim_ZP_TPP_Pistol_CrouchToProne_001.fbx` | Current | Player — Pistol_CrouchToProne |
| `Anim_ZP_TPP_Pistol_HardLand_001.fbx` | Current | Player — Pistol_HardLand |
| `Anim_ZP_TPP_Pistol_ProneToCrouch_001.fbx` | Current | Player — Pistol_ProneToCrouch |
| `Anim_ZP_TPP_Pivot180Left_001.fbx` | Current | Player — Pivot180Left |
| `Anim_ZP_TPP_Pivot180Right_001.fbx` | Current | Player — Pivot180Right |
| `Anim_ZP_TPP_RailVault_001.fbx` | Current | Player — Unarmed_VaultLow |
| `Anim_ZP_TPP_Reverse_Back_001.fbx` | Current | Player — Reverse_Back |
| `Anim_ZP_TPP_Reverse_Fwd_001.fbx` | Current | Player — Reverse_Fwd |
| `Anim_ZP_TPP_Reverse_L_001.fbx` | Current | Player — Reverse_L |
| `Anim_ZP_TPP_Reverse_R_001.fbx` | Current | Player — Reverse_R |
| `Anim_ZP_TPP_Rifle_CrouchToProne_001.fbx` | Current | Player — Rifle_CrouchToProne |
| `Anim_ZP_TPP_Rifle_HardLand_001.fbx` | Current | Player — Rifle_HardLand |
| `Anim_ZP_TPP_Rifle_ProneToCrouch_001.fbx` | Current | Player — Rifle_ProneToCrouch |
| `Anim_ZP_TPP_Start_Back_001.fbx` | Current | Player — Start_Back |
| `Anim_ZP_TPP_Start_Fwd_001.fbx` | Current | Player — Start_Fwd |
| `Anim_ZP_TPP_Start_L_001.fbx` | Current | Player — Start_L |
| `Anim_ZP_TPP_Start_R_001.fbx` | Current | Player — Start_R |
| `Anim_ZP_TPP_Stop_Back_001.fbx` | Current | Player — Stop_Back |
| `Anim_ZP_TPP_Stop_Fwd_001.fbx` | Current | Player — Stop_Fwd |
| `Anim_ZP_TPP_Stop_L_001.fbx` | Current | Player — Stop_L |
| `Anim_ZP_TPP_Stop_R_001.fbx` | Current | Player — Stop_R |
| `Anim_ZP_TPP_Unarmed_CrouchToProne_001.fbx` | Current | Player — Unarmed_CrouchToProne |
| `Anim_ZP_TPP_Unarmed_HardLand_001.fbx` | Current | Player — Unarmed_HardLand |
| `Anim_ZP_TPP_Unarmed_ProneToCrouch_001.fbx` | Current | Player — Unarmed_ProneToCrouch |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Unarmed

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Jump_Unarmed_Vertical_001.fbx` | Current | Player — Unarmed_Jump_Flight |
| `Anim_ZP_TPP_JumpAir_Unarmed_001.fbx` | Current | Player — Unarmed_Jump_Airborne |
| `Anim_ZP_TPP_JumpLand_Unarmed_001.fbx` | Current | Player — Unarmed_Jump_Touchdown |
| `Anim_ZP_TPP_JumpStart_Unarmed_001.fbx` | Current | Player — Unarmed_Jump_Takeoff |
| `Anim_ZP_TPP_VaultLow_Unarmed_RM_001.fbx` | Available | — |

### Assets/_Project/ThirdPerson/ZP_Gameplay_TPP/Unarmed/Slide

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Unarmed_Slide_Fwd_RM_001.fbx` | Current | Player — Unarmed_Slide |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Directional/CrouchWalk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_CrouchWalk_Back_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk, Unarmed_Crouch_Walk_Bwd · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_BackL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_BackR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_Fwd_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk, Unarmed_Crouch_Walk_Fwd · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_FwdL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_FwdR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_L_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk, Unarmed_Crouch_Walk_Left · TPP_Unarmed_Blends — CrouchWalk |
| `Anim_ZP_TPP_Loco_CrouchWalk_R_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Walk, Unarmed_Crouch_Walk_Right · TPP_Unarmed_Blends — CrouchWalk |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Directional/ProneCrawl

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_ProneCrawl_Back_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_BackL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_BackR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_Fwd_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_FwdL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_FwdR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_L_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |
| `Anim_ZP_TPP_Loco_ProneCrawl_R_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_ProneCrawl · TPP_Unarmed_Blends — ProneCrawl |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Directional/Run

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_Run_Back_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog, Unarmed_Jog_Bwd · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_BackL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_BackR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_Fwd_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog, Unarmed_Jog_Fwd · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_FwdL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_FwdR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_L_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog, Unarmed_Jog_Left · TPP_Unarmed_Blends — Run |
| `Anim_ZP_TPP_Loco_Run_R_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Jog, Unarmed_Jog_Right · TPP_Unarmed_Blends — Run |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Directional/Sprint

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_Sprint_Back_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_BackL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_BackR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_Fwd_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_FwdL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_FwdR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_L_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |
| `Anim_ZP_TPP_Loco_Sprint_R_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Sprint · TPP_Unarmed_Blends — Sprint |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Directional/Walk

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_Walk_Back_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk, Unarmed_Walk_Bwd · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_BackL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_BackR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_Fwd_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk, Unarmed_Walk_Fwd · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_FwdL_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_FwdR_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_L_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk, Unarmed_Walk_Left · TPP_Unarmed_Blends — Walk |
| `Anim_ZP_TPP_Loco_Walk_R_Unarmed_Blend_InPlace_001.fbx` | Current | Player — Unarmed_Walk, Unarmed_Walk_Right · TPP_Unarmed_Blends — Walk |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Originals/Movement

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_CrouchEntry_Unarmed_Adapted_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Entry · TPP_Unarmed_Blends — Unarmed_Crouch_Entry |
| `Anim_ZP_TPP_Loco_CrouchExit_Unarmed_Adapted_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Exit · TPP_Unarmed_Blends — Unarmed_Crouch_Exit |
| `Anim_ZP_TPP_Loco_CrouchIdle_Unarmed_Adapted_InPlace_001.fbx` | Current | Player — Unarmed_Crouch_Idle · TPP_Unarmed_Blends — Unarmed_Crouch_Idle |
| `Anim_ZP_TPP_Loco_CrouchWalk_Fwd_Unarmed_Adapted_RM_001.fbx` | Available | — |
| `Anim_ZP_TPP_Loco_ProneCrawl_Fwd_Unarmed_Adapted_RM_001.fbx` | Available | — |
| `Anim_ZP_TPP_Loco_Run_Fwd_Unarmed_InPlace_001.fbx` | Available | — |
| `Anim_ZP_TPP_Loco_Sprint_Fwd_Unarmed_RM_001.fbx` | Available | — |
| `Anim_ZP_TPP_Loco_StandToProne_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_ProneToStand, Unarmed_StandToProne |
| `Anim_ZP_TPP_Loco_TacSprint_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_Tactical |
| `Anim_ZP_TPP_Loco_Walk_Fwd_Unarmed_RM_001.fbx` | Available | — |

### Assets/_Project/ThirdPerson/ZP_Unarmed_TPP/Originals/Traversal

| Asset | Stage | Animator state or blend tree |
| --- | --- | --- |
| `Anim_ZP_TPP_Loco_DiveToProne_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_DiveToProne |
| `Anim_ZP_TPP_Loco_LedgeClimbUp_Fwd_Unarmed_RM_001.fbx` | Current | Player — Unarmed_Climb |
| `Anim_ZP_TPP_Loco_LedgeHang_Unarmed_InPlace_001.fbx` | Current | Player — Unarmed_Hang |
| `Anim_ZP_TPP_Loco_LedgeShimmy_L_Unarmed_RM_001.fbx` | Current | Player — Unarmed_ShimmyL |
| `Anim_ZP_TPP_Loco_LedgeShimmy_R_Unarmed_RM_001.fbx` | Current | Player — Unarmed_ShimmyR |
| `Anim_ZP_TPP_Loco_Mantle_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_Mantle · TPP_Unarmed_Blends — Unarmed_Mantle |
| `Anim_ZP_TPP_Loco_MantleHigh_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_MantleHigh · TPP_Unarmed_Blends — Unarmed_MantleHigh |
| `Anim_ZP_TPP_Loco_Vault_Fwd_Unarmed_Adapted_RM_001.fbx` | Current | Player — Unarmed_Vault |

## Evidence and related notes

- Current rig and controllers — `Assets/_Project/ThirdPerson/Resources/ZeroPointLoadout.prefab` and `Assets/_Project/ThirdPerson/Generated`.
- Controller builders — `GameplayPicks.cs`, `ThirdPersonMotionBuilder.cs`, and `ThirdPersonActionBuilder.cs` under `Assets/_Project/Editor`.
- Runtime selection — `ThirdPersonMotor.cs`, `ThirdPersonMotor.Animation.cs`, and `ThirdPersonCombat.cs` under `Assets/_Project/ThirdPerson`.
- Behavioral coverage — `Assets/_Project/Editor/ThirdPersonRegression.cs` and the latest passing result in `Logs/Editor.log`.
- [[20 Third Person Loadout]] and [[21 Movement Animation Checklist]] give setup and authoring context. This snapshot uses the current assets and controller bindings for inventory status.

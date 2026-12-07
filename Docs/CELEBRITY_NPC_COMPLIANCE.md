# FAKEWORLD – Famous-Personality NPC Compliance & Verification Log

This document governs all celebrity-inspired NPC configurations in `Assets/StreamingAssets/Config/npcs.json`, `Assets/Resources/Config/npcs.json`, and `Assets/_Project/ScriptableObjects/Npcs/`.

## 1. Core Legal & Ethical Policy

1. **Authorized Likeness Only:** Real-person likenesses, voice recordings, trademarked logos, or copyrighted outfits must **never** be shipped without written authorization/licensing from the talent or rights holder.
2. **Original Archetype Fallback:** Where permission is not yet obtained, every celebrity slot uses `usesAuthorizedLikeness: false`, `licensingStatus: "OriginalArchetype_PendingOfficialLicense"`, and an **original stylized cartoon character archetype** (`Sky Star`, `Gold Beat`, `Poet Drift`, `Pink Poet`, `Stage Spark`) clearly labeled in both the Admin tools and in-game Dialogue Verification panel.
3. **No Invented Private Addresses or Real-Time Whereabouts:** FAKEWORLD never depicts private residences or claims to track real-time locations of real people.
4. **Live Reconfigurability Without Code Changes:** Administrators can edit, move, activate, deactivate, or replace any NPC slot via:
   - Unity Editor: `FAKEWORLD -> Open NPC & Celebrity Admin Window`
   - In-Game Runtime Console: press `F9`
   - Direct JSON edit: `Assets/StreamingAssets/Config/npcs.json`

---

## 2. Configured Celebrity Slot Registry

| Slot ID | In-Game Archetype Name | Reference Slot | Assigned Gameplay Location | Phase 1 Active? | Licensing Status | Biographical Source & Location Rule | Last Verified |
| :--- | :--- | :--- | :--- | :---: | :--- | :--- | :---: |
| `npc_celeb_sontung_archetype` | **Sky Star (V-Pop Icon)** | Son Tung M-TP | Home City: **Thai Binh** (Phase 1 Guest Stage at Hanoi Lakeside Music Pavilion) | **Yes** | `OriginalArchetype_PendingOfficialLicense` | Reflects publicly documented hometown of Thai Binh (Wikipedia & public Vietnamese entertainment press). Phase 1 places a fictional guest music stage in Hanoi; permanent stage moves to Thai Binh upon map release. | `2026-12-07` |
| `npc_celeb_binhgold_archetype` | **Gold Beat (Hip-Hop Archetype)** | Binh Gold | **Fictional Detention-Facility Quest Area** (`fictional_detention_quest_zone`) | No *(Admin toggleable)* | `OriginalArchetype_PendingOfficialLicense` | **Explicit Disclaimer:** Fictional detention-facility quest setting inspired by historical public news reporting. Never claims to represent current real-world location or legal status without updated verification. | `2026-12-07` |
| `npc_celeb_denvau_archetype` | **Poet Drift (Indie Rap Archetype)** | Den Vau | **Quang Ninh** – Fictional Sunset Acoustic Lounge | No *(Admin toggleable)* | `OriginalArchetype_PendingOfficialLicense` | Fictional coastal entertainment venue assigned for gameplay variety; does not depict private residence or real-time whereabouts. | `2026-12-07` |
| `npc_celeb_binz_archetype` | **Pink Poet (Urban Producer Archetype)** | Binz | **Ho Chi Minh City** – Fictional Downtown Rooftop Studio | No *(Admin toggleable)* | `OriginalArchetype_PendingOfficialLicense` | Fictional entertainment district studio assigned for gameplay variety; does not depict private residence or real-time whereabouts. | `2026-12-07` |
| `npc_celeb_karik_archetype` | **Stage Spark (Rap Coach Archetype)** | Karik | **Da Nang** – Fictional Riverside Amphitheater | No *(Admin toggleable)* | `OriginalArchetype_PendingOfficialLicense` | Fictional seaside amphitheater assigned for gameplay variety; does not depict private residence or real-time whereabouts. | `2026-12-07` |

## 3. Updating Biographical Verification

Before switching `usesAuthorizedLikeness` to `true` or modifying any real-world biographical reference:
1. Obtain and archive signed likeness/licensing documentation.
2. Verify factual accuracy against current authoritative public records.
3. Update `biographicalSource`, `lastVerifiedDate`, and `licensingStatus` in `FAKEWORLD -> Open NPC & Celebrity Admin Window` and click **Save JSON + Sync ScriptableObjects**.

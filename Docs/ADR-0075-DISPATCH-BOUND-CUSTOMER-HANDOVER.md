# ADR-0075 — Dispatch-Bound Customer Handover

**Date:** 11 December 2026  
**Status:** Implemented; Mac automated tests, universal build and native handover smoke passed; physical Windows/human/USB gates deferred
**Scope:** Issue #141, downstream of Issue #139

## Decision

`CustomPcDeliveryAuthority` owns the terminal delivery decision. It consumes the exact sealed package and its customer identity, without taking ownership of Inventory, Orders, Assembly, Quality or Economy. Only the delivery capability can commit `ActorHands → CustomerHandover`; generic package transfers cannot forge delivery.

A package must have a validated `DispatchStaging → ActorHands` receipt before delivery. Delivery and custody operation IDs are checked before physical movement. Receipt history is validated before replay, and historical deliveries retain the dispatch provenance requirement. The same command replays the same delivery receipt; changed reuse, duplicate delivery, wrong customer, stale revisions and damaged history fail without mutation.

The player reviews the delivery file, then confirms with a fresh interaction. The carry operation receives the station's reviewed context rather than an arbitrary binding and pose. Losing focus, pause, changing the held package or revision drift invalidates review. Physical placement failure retains the package in hands; failed domain commit restores its physical carry state. A delivered package cannot be reactivated through `ActivateSealedPackage`.

The r69 handover station is at `(1.20, 0, -4.12)`. The initial `(2.35, 0, -4.12)` placement was occluded by `OuterDeliveryCarton`, confirmed by a PlayMode raycast diagnostic. Decorative children remain Ignore Raycast. The station adds six renderers; expected whole-scene budgets become 479 active / 508 total, or 474 / 499 excluding the retail hero. Light/camera counts remain unchanged.

`PhysicalItemProjection.ReleaseInternal` rejects nonfinite positions, nonfinite or zero-length rotations before changing parent, ownership, physics or recovery state. This covers both ordinary drop and stable placement, including handover.

## Native başlangıç güvenilirliği — 11 Aralık ek kararı

Sonraki tanı çalışması, `work-ticket-missing` sırasında odak ve sanal klavyenin kapalı, etkileşim gate'inin açık olduğunu gösterdi. `Application.runInBackground` Input System aygıtını etkin tutmaya yetmez. Yalnız native smoke'un ürettiği Keyboard/Mouse/Gamepad aygıtları `runInBackground=enabled` özel layout'uyla oluşturulur. Normal oyuncu odak politikası, ProjectSettings ve motor pitch davranışı değiştirilmez. Regresyon testi, odaksız durumda bu aygıtların girdi aldığını ve normal klavye/farenin kapalı kaldığını doğrular. Başarısızlık logları neutral/press/check giriş durumunu saklar.

## Acceptance boundary

Fresh Unity EditMode/PlayMode, build and native runtime evidence is required. Historical August passes do not cover the December changes. Windows x64 IL2CPP/D3D11 and physical human input remain separate gates. USB checkpoint completion requires renewed device identity and readback verification. Payment, invoice, warranty, persistence, courier vehicles and multiple concurrent custom-PC jobs remain outside this slice.

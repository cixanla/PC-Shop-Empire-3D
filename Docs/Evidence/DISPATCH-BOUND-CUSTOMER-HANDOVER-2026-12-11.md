# Issue #141 — Dispatch-bound customer handover

**Date:** 11 December 2026  
**Technical source:** `617d80c1cd8c38f5f30f92ee3c90ea9a9808724e`  
**Final diagnostic-only source:** `6ee0bfb7a39b4909c66869ced521f9979d1c46c3`
**Draft PR:** [#142](https://github.com/cixanla/PC-Shop-Empire-3D/pull/142)  
**Status:** Mac automated tests, universal build and native handover smoke passed; issue remains open for separate acceptance gates.

## Sonraki doğrulama

Başlangıç kararlılığı notunun kökü daha sonra kanıtlandı ve düzeltildi. Güncel `526a722` oyun/test source sonucu `822/822 + 198/198`, üç native koşu ve bulut hattı için [NATIVE-INPUT-CLOUD-2026-12-11.md](NATIVE-INPUT-CLOUD-2026-12-11.md) kaydını kullanın. Aşağıdaki sonuçlar önceki checkpoint tarihçesidir.

## Changes and observed defects

- Resumed the preserved r69 worktree on the canonical Mac checkout.
- Unity initially exited with code 198 before executing tests because the Editor license was unavailable. The user approved the updated terms and signed in; Unity tests then ran normally. The failed launch is not test evidence.
- Fresh PlayMode diagnostic reproduced the blocked focus ray: `OuterDeliveryCarton:1.110347` was nearer than `CustomPcCustomerHandoverFocusTarget:1.400437`. The station moved from x=2.35 to x=1.20; the subsequent handover test passed.
- Invalid physical release poses now fail before parent, ownership or Rigidbody changes. NaN/infinity/zero quaternion cases cover both drop and stable placement.
- Delivery requires a dispatch pickup receipt. Reused custody operation IDs fail in preflight, before physical movement.
- Handover uses the reviewed station context, with pause/focus/revision checks. Successful delivery hides the same package and cannot be reversed through direct activation.
- Two bounded read-only helper audits identified the dispatch bypass, operation preflight mismatch, public handover bypass and terminal reactivation risks. Findings were integrated by the sole Mac writer; helpers were closed.

## Evidence

| Gate | Result |
|---|---|
| Packaging/handover/readability PlayMode, final targeted run | 8/8 PASS; failure/skip/inconclusive 0 |
| Full EditMode at technical source | 822/822 PASS; 158.15881 s; failure/skip/inconclusive 0 |
| Full PlayMode at technical source | 197/197 PASS; 904.104853 s; failure/skip/inconclusive 0 |
| Universal Mac build | PASS; Development/StrictMode, 330941342 bytes, arm64 + x86_64, deep/strict codesign valid |
| Graphical native handover smoke | PASS; Apple M1/Metal, 1280×720, exit 0; exact package/customer, six custody receipts, terminal hidden projection, replay and upstream invariants |
| Diagnostic-only final delta | Two success-marker renderer totals corrected to 499/508; no gameplay, test assertion or scene changes. Targeted PlayMode 2/2 PASS; universal build/codesign PASS |
| Final-source native reruns | Handover, assembly readability and retail readability PASS, each exit 0; three assembly + three retail screenshots; glare 0, retail minimum contrast 1.338 |
| Local Repository Guard and diff check | PASS |
| GitHub Repository Guard | [48746997211](https://github.com/cixanla/PC-Shop-Empire-3D/actions/runs/48746997211), PASS at technical source |

Full 822/197 test evidence belongs to `617d80c`. The later `6ee0bfb` changes only two successful-log strings that still contained historical renderer totals. The underlying scene-budget assertions already checked 499/508 and passed. The two affected PlayMode tests and the universal build were rerun for this delta; the full suite was not redundantly rerun. Final build executable SHA-256: `78af9a3cf89d0a3448d85bdbf283b33909ce8250b22c0cc0fd2aa42aa074859b`.

Raw artifacts originate in `/private/tmp/pse-issue141-resume-X93Du2` and are retained under `/Users/cixanla/Developer/PCShopEmpire3D/TestResults/issue141-2026-12-11-eISDwp`. Source/copy comparison passed for 17 accepted logs/results and six final screenshots. The full evidence package, including separate diagnostic failures, build inspection and guard output, passed SHA-256 readback `33/33`; `SHA256SUMS` hash is `8d213af265bc1de8532764090730178e194f4d39aebfd7b43d2f22b5881400c7`. No Unity Editor, player, Bee or shader-compiler process remained at final inspection.

One final-source native attempt exited 1 in the nested work-ticket prerequisite with `smoke.work-ticket-missing`, before packaging/handover. The next run of the same binary passed completely (`native-final-focused.log`); the failed run remains in `diagnostics/native-final.log`. A window-focus interaction was attempted during the successful rerun, but the root cause is not established by that correlation. This is an observed native automation reliability limitation, not a suppressed test result or a confirmed gameplay fix.

A bounded read-only follow-up confirmed that `MovePlayerToCustomPcWorkTicketStation` sets the camera pivot directly while `FirstPersonMotor.UpdateLook` restores its internal pitch on subsequent frames. It did not establish that this caused the observed failure. The next native reliability investigation should capture the prerequisite's neutral/press/check frames, focus/pause state, input event/consumption and station early-return reason, then cover pitch synchronization and controlled focus transitions. No speculative motor or input change was applied in this checkpoint; the helper was closed after reporting.

## Human input scenario (not yet executed by a person)

1. Complete the current quality release, inspect and seal the exact custom-PC package.
2. Pick up the package, stage it at dispatch, then pick it up again.
3. Focus the customer handover point, press `E` to review, then press a fresh `E` to deliver. The package should disappear once and the station should show delivery completed.
4. Repeat with gamepad `A`. During review, look away or pause and return: a fresh review must be required before delivery.

Automated PlayMode/native input covers these paths; it is not a claim that the user performed this human scenario.

## Preserved state and external gates

`ProjectSettings.asset` SHA-256 remains `b1b99a75273d4a1c7737da9cb5ab4fa8e0fc5a414b367c3506078584aeca0244`. The pre-existing ProBuilder setting remains unstaged with SHA-256 `20e33f89c50cf395e10b9ec90ba16b027561a87de80917ae86baaa92fcea001b`. Scene-generation whitespace and float serialization collateral was removed only from previously clean generated assets.

Windows connection returned `Host is down`; no Windows validation is claimed. `/Volumes/cixanla` is a mounted 125.8 GB USB volume with approximately 121.7 GB free, but its canonical backup identity/readback has not been established in this run. No USB write was performed. Physical human input, Windows IL2CPP/D3D11 and USB checkpoint remain open gates; synthetic input is not human acceptance.

## Next product dependency

The next candidate is exact-quote custom-PC cash settlement and a visible payment summary. It must include authorized terminal inventory/claim closure with preserved history; adding money alone would leave the reserved parts liable to inconsistent ownership. Save/load remains required before claiming persistent player progress. This note does not claim settlement, invoice, warranty or save/load implementation.

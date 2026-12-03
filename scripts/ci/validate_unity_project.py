#!/usr/bin/env python3
"""Fast, cross-platform structural validation for this Unity project.

This does not replace opening the project in Unity or running gameplay tests.
It intentionally uses only the Python standard library.
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
ERRORS: list[str] = []
CHECKS: list[str] = []


def fail(message: str) -> None:
    ERRORS.append(message)


def check(condition: bool, success: str, failure: str) -> None:
    if condition:
        CHECKS.append(success)
    else:
        fail(failure)


def read_text(relative_path: str) -> str | None:
    path = ROOT / relative_path
    try:
        return path.read_text(encoding="utf-8-sig")
    except OSError as exc:
        fail(f"Could not read {relative_path}: {exc}")
        return None


def validate_project_layout() -> None:
    required = (
        "Assets",
        "Packages",
        "ProjectSettings",
        "Assets/Player",
        "Assets/Player/Experiments",
        "docs",
        "scripts/ci",
    )
    missing = [item for item in required if not (ROOT / item).is_dir()]
    check(
        not missing,
        "Required Unity and documentation directories exist",
        "Missing directories: " + ", ".join(missing),
    )

    editor_version = read_text("ProjectSettings/ProjectVersion.txt")
    check(
        editor_version is not None
        and re.search(r"(?m)^m_EditorVersion:\s*\d+\.\d+\.\d+[abfp]\d+", editor_version) is not None,
        "Unity editor version is recorded",
        "ProjectSettings/ProjectVersion.txt has no valid m_EditorVersion entry",
    )


def validate_packages() -> None:
    manifest_text = read_text("Packages/manifest.json")
    if manifest_text is None:
        return

    try:
        manifest = json.loads(manifest_text)
    except json.JSONDecodeError as exc:
        fail(f"Packages/manifest.json is invalid JSON: {exc}")
        return

    dependencies = manifest.get("dependencies")
    if not isinstance(dependencies, dict):
        fail("Packages/manifest.json has no dependencies object")
        return

    required_packages = (
        "com.cysharp.unitask",
        "com.unity.addressables",
        "com.unity.cinemachine",
        "com.unity.inputsystem",
        "com.unity.render-pipelines.high-definition",
    )
    missing = [name for name in required_packages if name not in dependencies]
    check(
        not missing,
        "Required package dependencies are declared",
        "Missing package dependencies: " + ", ".join(missing),
    )


def validate_input_actions() -> None:
    actions_text = read_text("Assets/Player/Input/UniversalInputActions.inputactions")
    if actions_text is None:
        return

    try:
        data = json.loads(actions_text)
    except json.JSONDecodeError as exc:
        fail(f"UniversalInputActions.inputactions is invalid JSON: {exc}")
        return

    maps = data.get("maps", [])
    player_map = next(
        (item for item in maps if item.get("name") == "Player"),
        None,
    )
    if player_map is None:
        fail("Input Actions asset does not contain a Player action map")
        return

    actual_actions = {
        action.get("name")
        for action in player_map.get("actions", [])
        if isinstance(action, dict)
    }
    required_actions = {"Move", "CameraLook", "Jump", "Run", "Crouch", "Zoom", "Dash", "CamSwitch"}
    missing = sorted(required_actions - actual_actions)
    check(
        not missing,
        "Player action map contains the expected controller actions",
        "Player action map is missing: " + ", ".join(missing),
    )


def validate_build_scenes() -> None:
    build_settings = read_text("ProjectSettings/EditorBuildSettings.asset")
    if build_settings is None:
        return

    entries = re.split(r"(?m)^\s*-\s+enabled:\s*", build_settings)[1:]
    enabled_scenes: list[tuple[str, str]] = []

    for entry in entries:
        enabled_value = entry.splitlines()[0].strip() if entry.splitlines() else ""
        if enabled_value != "1":
            continue

        path_match = re.search(r"(?m)^\s*path:\s*(.+?)\s*$", entry)
        guid_match = re.search(r"(?m)^\s*guid:\s*([0-9a-fA-F]{32})\s*$", entry)
        if path_match is None or guid_match is None:
            fail("An enabled Build Settings scene entry is missing its path or GUID")
            continue

        enabled_scenes.append((path_match.group(1).strip(), guid_match.group(1).lower()))

    check(
        bool(enabled_scenes),
        "At least one scene is enabled in Build Settings",
        "No enabled scenes were found in ProjectSettings/EditorBuildSettings.asset",
    )

    for scene_path, scene_guid in enabled_scenes:
        scene = ROOT / scene_path
        meta = ROOT / f"{scene_path}.meta"

        if not scene.is_file():
            fail(f"Enabled Build Settings scene does not exist: {scene_path}")
            continue
        if not meta.is_file():
            fail(f"Enabled scene has no .meta file: {scene_path}.meta")
            continue

        meta_text = meta.read_text(encoding="utf-8-sig")
        meta_match = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$", meta_text)
        if meta_match is None:
            fail(f"Scene metadata has no valid GUID: {scene_path}.meta")
        elif meta_match.group(1).lower() != scene_guid:
            fail(f"Scene GUID mismatch between Build Settings and {scene_path}.meta")

    if enabled_scenes and not ERRORS:
        CHECKS.append("Enabled Build Settings scenes and their GUID references resolve")


def validate_required_tags() -> None:
    tag_manager = read_text("ProjectSettings/TagManager.asset")
    if tag_manager is None:
        return

    tag_section = re.search(
        r"(?ms)^\s*tags:\s*\n(.*?)(?=^\s*layers:)",
        tag_manager,
    )
    if tag_section is None:
        fail("ProjectSettings/TagManager.asset has no readable tags section")
        return

    tags = {
        line.strip().removeprefix("-").strip()
        for line in tag_section.group(1).splitlines()
        if line.strip().startswith("-")
    }
    required_tags = {"FPSVCam", "TPSVCam"}
    missing = sorted(required_tags - tags)
    check(
        not missing,
        "FPSVCam and TPSVCam tags are defined",
        "Missing required tags: " + ", ".join(missing),
    )


def validate_script_metadata() -> None:
    player_assets = ROOT / "Assets/Player"
    scripts = sorted(player_assets.rglob("*.cs"))
    missing: list[str] = []
    invalid: list[str] = []
    seen_guids: dict[str, str] = {}

    for script in scripts:
        meta = Path(str(script) + ".meta")
        if not meta.is_file():
            missing.append(meta.relative_to(ROOT).as_posix())
            continue

        meta_text = meta.read_text(encoding="utf-8-sig")
        match = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})\s*$", meta_text)
        if match is None:
            invalid.append(meta.relative_to(ROOT).as_posix())
            continue

        guid = match.group(1).lower()
        previous = seen_guids.get(guid)
        if previous is not None:
            fail(
                f"Duplicate C# asset GUID {guid}: "
                f"{previous} and {meta.relative_to(ROOT).as_posix()}"
            )
        else:
            seen_guids[guid] = meta.relative_to(ROOT).as_posix()

    check(
        not missing,
        f"All {len(scripts)} Player C# files have .meta files",
        "C# files missing .meta files: " + ", ".join(missing[:20]),
    )
    check(
        not invalid,
        "Player C# metadata contains valid GUIDs",
        "C# metadata with missing/invalid GUIDs: " + ", ".join(invalid[:20]),
    )


def validate_runtime_source_contracts() -> None:
    state_machine = read_text("Assets/Player/Scripts/StateMachines/Base/StateMachine.cs")
    if state_machine is not None:
        check(
            state_machine.count("ReferenceEquals(transition.To, CurrentState.State)") >= 2,
            "State machine skips self-target transitions so landing transitions are not starved",
            "State machine must skip self-target global and local transitions",
        )

    input_manager = read_text("Assets/Player/Input/UniversalInputManager.cs")
    if input_manager is not None:
        check(
            "binding.Action.performed -= binding.Performed" in input_manager
            and "binding.Action.canceled -= binding.Canceled" in input_manager
            and "UnregisterPlayerInputActions();" in input_manager,
            "Input action callbacks are unsubscribed during teardown",
            "Input action callback teardown is incomplete",
        )

    player_context = read_text("Assets/Player/Scripts/Locomotion/Interface/Context/PlayerContext.cs")
    if player_context is not None:
        check(
            "TryRegister(" in player_context
            and "Unregister(" in player_context
            and "ReferenceEquals(_owner, owner)" in player_context,
            "Static player context enforces a single active owner",
            "Static player context must enforce owner registration and teardown",
        )

    camera_dependencies = read_text("Assets/Player/Scripts/Managers/CameraDependencies.cs")
    if camera_dependencies is not None:
        check(
            "context.Token" not in camera_dependencies
            and "InstantiateAsync(cancellationToken)" in camera_dependencies,
            "Camera Addressables initialization receives the active cancellation token",
            "Camera dependency initialization contains stale or missing cancellation-token propagation",
        )

    addressable_loaders = (
        "Assets/Player/Scripts/Managers/Movement/PlayerGroundMovementManager.cs",
        "Assets/Player/Scripts/Managers/Movement/PlayerInAirMovementManager.cs",
        "Assets/Player/Scripts/Locomotion/Locomotion/PlayerJumpManager.cs",
        "Assets/Player/Scripts/Camera/Core/CameraInput.cs",
        "Assets/Player/Scripts/Camera/Core/CameraPositionManager.cs",
        "Assets/Player/Scripts/Camera/Core/CameraRotation.cs",
        "Assets/Player/Scripts/Camera/Effects/EffectsManager.cs",
        "Assets/Player/Scripts/Managers/CameraDependencies.cs",
    )
    cancellation_handling_complete = True
    for loader_path in addressable_loaders:
        loader_source = read_text(loader_path)
        if loader_source is None or "catch (OperationCanceledException)" not in loader_source:
            cancellation_handling_complete = False
    check(
        cancellation_handling_complete,
        "Addressables cancellation releases handles without logging expected teardown as a load failure",
        "Every Addressables loader must handle OperationCanceledException separately and release its handle",
    )

    air_settings = read_text("Assets/Player/Scripts/Locomotion/SOs/InAirMovementSettings.cs")
    air_manager = read_text("Assets/Player/Scripts/Managers/Movement/PlayerInAirMovementManager.cs")
    movement_dependencies = read_text("Assets/Player/Scripts/Managers/MovementDependencies.cs")
    if air_settings is not None and air_manager is not None and movement_dependencies is not None:
        check(
            "GravityAcceleration" in air_settings
            and "AirDrag" in air_settings
            and "Settings.GravityAcceleration" in air_manager
            and "Settings.AirDrag" in air_manager
            and "-30.0f" not in movement_dependencies
            and "0.2f * deltaTime" not in movement_dependencies,
            "Air gravity and drag are configurable through the in-air settings asset",
            "Air gravity/drag must use serialized settings instead of hard-coded movement constants",
        )


def validate_ide_hygiene() -> None:
    ide_files = [
        path.relative_to(ROOT).as_posix()
        for path in ROOT.rglob("*")
        if path.is_file() and ".idea" in path.parts
    ]
    check(
        not ide_files,
        "No IDE workspace files are tracked in the project tree",
        "Remove IDE-local workspace files: " + ", ".join(ide_files[:20]),
    )


def main() -> int:
    validate_project_layout()
    validate_packages()
    validate_input_actions()
    validate_build_scenes()
    validate_required_tags()
    validate_script_metadata()
    validate_runtime_source_contracts()
    validate_ide_hygiene()

    for item in CHECKS:
        print(f"PASS: {item}")

    for item in ERRORS:
        print(f"ERROR: {item}", file=sys.stderr)

    print(f"\nValidation summary: {len(CHECKS)} passed, {len(ERRORS)} failed.")
    return 1 if ERRORS else 0


if __name__ == "__main__":
    raise SystemExit(main())

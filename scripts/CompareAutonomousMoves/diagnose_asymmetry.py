"""Run order and RNG controls on temporary copies of the approved source archive."""

import argparse
import json
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile


PLAYER_THINK = "else AutonomousController.Think(this, Player, Enemy, enemy: false, autoSelectPlayer, dt, random);"
ENEMY_THINK = "AutonomousController.Think(this, Enemy, Player, enemy: true, autoSelect: true, dt, random);"


def replace(source, old, new):
    if source.count(old) != 1:
        raise ValueError(f"Approved source anchor missing or repeated: {old}")
    return source.replace(old, new, 1)


def change(source, controls):
    if "think" in controls:
        source = replace(source, PLAYER_THINK + "\n        " + ENEMY_THINK, PLAYER_THINK)
        line = "if (ControlMode == PlayerControlMode.Manual) UpdateManual(dt);"
        source = replace(source, line, ENEMY_THINK + "\n        " + line)
    if "action" in controls:
        source = replace(source, "UpdateAction(Player, Enemy, dt);\n        if (!Finished) UpdateAction(Enemy, Player, dt);",
                         "UpdateAction(Enemy, Player, dt);\n        if (!Finished) UpdateAction(Player, Enemy, dt);")
    if "contacts" in controls:
        source = replace(source, "foreach (var p in Projectiles)",
                         "foreach (var p in Enumerable.Reverse(Projectiles))")
    if "push" in controls:
        source = replace(source, "Player.MovePush(World, Enemy, dt); Enemy.MovePush(World, Player, dt);",
                         "Enemy.MovePush(World, Player, dt); Player.MovePush(World, Enemy, dt);")
    if "streams" in controls:
        # Start both streams at the same seed to give each side the same nth draw.
        # This intentionally correlates their draws, as a control for assignment.
        source = replace(source, "private Random random;", """private Random random;
    private Random rightRandom = null!;
    private Random RandomFor(Fighter actor) => actor == Player ? random : rightRandom;""")
        source = replace(source, "Events.Clear(); random = new(seed);", "Events.Clear(); random = new(seed); rightRandom = new(seed);")
        source = replace(source, PLAYER_THINK, PLAYER_THINK.replace("dt, random", "dt, RandomFor(Player)"))
        source = replace(source, ENEMY_THINK, ENEMY_THINK.replace("dt, random", "dt, RandomFor(Enemy)"))
        source = replace(source, "2 * random.NextDouble()", "2 * RandomFor(actor).NextDouble()")
        source = replace(source, "random.NextDouble() * 100", "RandomFor(actor).NextDouble() * 100")
    return source


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--dotnet", default="dotnet")
    args = parser.parse_args()
    dotnet = shutil.which(args.dotnet)
    if dotnet is None:
        parser.error("dotnet SDK not found")
    dotnet = str(Path(dotnet).absolute())
    script = Path(__file__).with_name("CompareAutonomousMoves.cs")
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    variants = {
        "symmetric": (), "think": ("think",), "action": ("action",), "contacts": ("contacts",),
        "push": ("push",), "streams": ("streams",), "streams-think": ("streams", "think"),
    }
    with tempfile.TemporaryDirectory(prefix="battle-asymmetry-") as directory:
        root = Path(directory)
        with tarfile.open(args.archive) as archive:
            archive.extractall(root, filter="data")
        battle_path = root / "src/LivingEmerald.Core/Battle.cs"
        original = battle_path.read_text()
        runner = script.read_text()
        # The archive predates the opt-in settings. The mirror modes use only the original constructor.
        trial_start = runner.index("    var trial = mode switch")
        trial_end = runner.index("    if (scratch)", trial_start)
        runner = replace(runner[:trial_start] + runner[trial_end:], "profiles[second], trial", "profiles[second]")
        (root / "scripts/CompareAutonomousMoves/CompareAutonomousMoves.cs").write_text(runner)
        for name, controls in variants.items():
            battle_path.write_text(change(original, controls))
            subprocess.run([dotnet, "run", "-c", "Release", "--file", str(script.relative_to(script.parents[2])),
                            "--", str(output / f"{name}.json"), "--mirror-symmetric"], cwd=root, check=True)
    (output / "controls.json").write_text(json.dumps(variants, indent=2) + "\n")


if __name__ == "__main__":
    main()

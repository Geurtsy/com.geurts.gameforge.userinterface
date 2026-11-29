"""Verify the release gate against an isolated copy of the current evidence."""
import copy
import json
from pathlib import Path
import subprocess
import tempfile


def main():
    root = Path(__file__).resolve().parents[2]
    with tempfile.TemporaryDirectory(prefix="forge-ui-release-") as temporary:
        fixture = Path(temporary) / "fixture"
        subprocess.run(
            ["git", "clone", "--no-hardlinks", str(root), str(fixture)],
            check=True, capture_output=True,
        )
        evidence = fixture / "Documentation~/AIUsabilityValidation.json"
        current = json.loads(evidence.read_bytes())
        gate = fixture / "Tools~/Validate-Release.ps1"
        command = ["pwsh", "-NoProfile", "-File", str(gate), "-RequireUnityEvidence"]

        def verify(label, result, expected):
            evidence.write_text(json.dumps(result), encoding="utf-8")
            run = subprocess.run(command, cwd=fixture, text=True, capture_output=True)
            assert (run.returncode == 0) == expected, (label, run.stdout, run.stderr)
            print(label)

        verify("Accepts the current Git-resolved evidence", current, True)
        for path, replacement in (
            (("testedPackageSources", 0, "source"), "embedded"),
            (("compilerQualification", "diagnostics"), 1),
            (("integrationRecipes", 0, "passedTests"), []),
            (("failed",), 1),
        ):
            changed = copy.deepcopy(current)
            owner = changed
            for part in path[:-1]:
                owner = owner[part]
            owner[path[-1]] = replacement
            verify("Rejects changed " + ".".join(map(str, path)), changed, False)


if __name__ == "__main__":
    main()

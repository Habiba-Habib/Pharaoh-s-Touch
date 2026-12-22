import json
import unittest
import wave
from pathlib import Path

FOLDER = Path(__file__).resolve().parents[1] / (
    "unity_museum/Virtual_Museum/Assets/Resources/Narration"
)


class NarrationCatalogTests(unittest.TestCase):
    def test_clips_match_generated_transcripts(self):
        catalog = json.loads((FOLDER / "catalog.json").read_text(encoding="utf-8-sig"))
        manifest = json.loads((FOLDER / "manifest.json").read_text(encoding="utf-8-sig"))
        generated = {item["id"]: item for item in manifest["entries"]}
        self.assertEqual(len(generated), len(catalog["entries"]))
        for entry in catalog["entries"]:
            with self.subTest(exhibit=entry["id"]):
                text = (entry["name"] + ". " + entry["period"] + " " +
                        entry["description"] + " " + entry["significance"])
                record = generated[entry["id"]]
                self.assertEqual(record["text"], text)
                clip = FOLDER / (entry["id"] + ".wav")
                self.assertEqual(record["audioBytes"], clip.stat().st_size)
                with wave.open(str(clip), "rb") as audio:
                    self.assertGreater(audio.getnframes(), 0)


if __name__ == "__main__":
    unittest.main()

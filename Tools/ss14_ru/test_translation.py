"""Run with python -B Tools/ss14_ru/test_translation.py."""
from contextlib import redirect_stderr, redirect_stdout
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from keyfinder import catalog, parse
from translation import run


class OfflineTests(unittest.TestCase):
    def setUp(self):
        temp = TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.root = Path(temp.name)
        self.project = self.root / "Game project"
        self.res = self.project / "Resources"
        self.en = self.res / "Locale/en-US"
        self.ru = self.res / "Locale/ru-RU"
        self.donor = self.root / "Old translations"
        self.out = self.root / "Review"
        for path in (self.en, self.ru, self.res / "Prototypes", self.donor):
            path.mkdir(parents=True)
        (self.project / "SpaceStation14.slnx").touch()
        (self.res / "Prototypes/Things.test.yml").write_text("""
- type: entity
  id: Base
  name: device
  description: Test {0}
- type: entity
  id: Other
  name: another device
  suffix: Other suffix
- type: entity
  id: !type:CreateVariants
    values: [ Unit, UnitAlt ]
  parent: !type:CreateVariants
    sequences: [ [Base, Other], [Other, Base] ]
- type: entity
  id: Custom
  localizationId: special-key
  name: special device
""", encoding="utf-8")
        (self.en / "a.ftl").write_text("""# A comment
-key = Test term
key = Hello { $name }
    .hint = Hint
select = { $count ->
    [one] One
   *[other] Many
}
""", encoding="utf-8")
        (self.ru / "b.ftl").write_text("""# Перенесено из другого файла
key = Привет { $name }
ent-Base = прибор
only =
    .info = Дополнительный атрибут
""", encoding="utf-8-sig")
        (self.donor / "donor.ftl").write_text("""key = Старый текст
    .hint = Подсказка
select = Счётчик без переменной
""", encoding="utf-8")

    def execute(self, output=None):
        with redirect_stdout(StringIO()):
            return run(self.project, self.donor, output)

    def test_preview(self):
        before = {p: p.read_bytes() for p in self.root.rglob("*") if p.is_file()}
        self.assertEqual(self.execute(), self.execute(self.out))
        self.assertEqual(before, {p: p.read_bytes() for p in before})
        draft = catalog(self.out / "ru-RU")
        self.assertEqual(draft["key"].fields, {"": "Привет { $name }", "hint": "Подсказка"})
        self.assertEqual(draft["key"].path, Path("a.ftl"))
        self.assertEqual(draft["-key"].fields[""], "Test term")
        self.assertEqual(draft["only"].fields, {"info": "Дополнительный атрибут"})
        self.assertIn("[other] Many", draft["select"].fields[""])
        self.assertIn("donor-rejected", (self.out / "review.tsv").read_text("utf-8"))
        self.assertEqual(draft["ent-Unit"].fields[""], "{ ent-Base }")
        self.assertEqual(draft["ent-UnitAlt"].fields[""], "{ ent-Other }")
        self.assertEqual(draft["ent-UnitAlt"].fields["desc"], "{ ent-Base.desc }")
        self.assertEqual(draft["ent-Base"].fields[""], "прибор")
        self.assertEqual(draft["ent-Base"].fields["desc"], '{ "Test {0}" }')
        self.assertEqual(draft["special-key"].path, Path("prototypes/things.test.ftl"))

    def test_reject_unsafe_output(self):
        for dest in (self.project / "output", self.ru / "output", self.donor / "output", self.root):
            with self.assertRaises(ValueError):
                self.execute(dest)

    def test_duplicate_in_different_file(self):
        (self.ru / "duplicate.ftl").write_text("key = Дубль\n", encoding="utf-8")
        with self.assertRaisesRegex(ValueError, "duplicate key"):
            self.execute(self.out)
        self.assertFalse(self.out.exists())

    def test_bad_donor_is_reported_without_importing_any_of_that_file(self):
        broken = self.donor / "broken.ftl"
        broken.write_text("ent-Base = wrong\n    .desc = bad\n    .desc = worse\n", encoding="utf-8")
        with redirect_stderr(StringIO()):
            counts = self.execute(self.out)
        self.assertEqual(counts["donor-file-skipped"], 1)
        self.assertIn("broken.ftl", (self.out / "review.tsv").read_text("utf-8"))
        self.assertEqual(catalog(self.out / "ru-RU")["ent-Base"].fields["desc"], '{ "Test {0}" }')

    def test_ss220_layout_and_multiple_donors(self):
        yml = self.res / "Prototypes/SS220/Entities/Clothing/beer_cap.yml"
        yml.parent.mkdir(parents=True)
        yml.write_text("""
- type: entity
  id: ClothingHeadBeerCap
  name: beer cap
  description: Test
- type: entity
  id: CapAlt
  parents: [ClothingHeadBeerCap]
  desc: Secondary
""", encoding="utf-8")
        manual = self.root / "SS14_SS220/Resources/Locale/ru-RU/ss220/clothing/beer_cap.ftl"
        manual.parent.mkdir(parents=True)
        manual.write_text("ent-ClothingHeadBeerCap = пивная кепка\n    .desc = { ent-Obsolete.desc }\n",
                          encoding="utf-8")
        fallback = self.root / "input.ftl"
        fallback.write_text("ent-ClothingHeadBeerCap = Кепка\n    .desc = Проверка\n", encoding="utf-8")
        with redirect_stdout(StringIO()):
            run(self.project, [self.root / "SS14_SS220", fallback], self.out, entities_only=True)
        draft = catalog(self.out / "ru-RU")
        cap = draft["ent-ClothingHeadBeerCap"]
        self.assertEqual(cap.path, Path("prototypes/ss220/entities/clothing/beer_cap.ftl"))
        self.assertEqual(cap.fields, {"": "пивная кепка", "desc": "Проверка"})
        self.assertEqual(draft["ent-CapAlt"].path, Path("prototypes/ss220/entities/clothing/beer_cap.ftl"))
        self.assertEqual(draft["ent-CapAlt"].fields[""], "{ ent-ClothingHeadBeerCap }")
        self.assertEqual(draft["ent-CapAlt"].fields["desc"], "Secondary")
        self.assertNotIn("key", draft)
        self.assertIn("special-key", draft)
        pending = self.out / "missing.ftl"
        queue = dict(parse(pending.read_text("utf-8"), pending))
        self.assertEqual(queue["ent-Base"].fields[""], "прибор")
        self.assertEqual(queue["ent-ClothingHeadBeerCap"].fields, cap.fields)
        self.assertIn("SS14_SS220/ss220/clothing/", (self.out / "review.tsv").read_text("utf-8"))

    def test_duplicate_donor_key_never_wins(self):
        (self.donor / "second.ftl").write_text("key = Версия два\n    .hint = Пример\n", encoding="utf-8")
        with redirect_stderr(StringIO()):
            counts = self.execute(self.out)
        self.assertEqual(counts["donor-duplicate"], 1)
        self.assertEqual(catalog(self.out / "ru-RU")["key"].fields["hint"], "Hint")

    def test_reference_audit_does_not_replace_current_values(self):
        (self.ru / "manual.ftl").write_text("""
ent-Other = { ent-Lost.desc }
ent-Unit = { ent-UnitAlt }
ent-UnitAlt = { ent-Unit }
""", encoding="utf-8")
        counts = self.execute(self.out)
        self.assertEqual(counts["broken-reference"], 1)
        self.assertEqual(counts["reference-cycle"], 1)
        self.assertEqual(catalog(self.out / "ru-RU")["ent-Other"].fields[""], "{ ent-Lost.desc }")

    def test_workspace_priority_and_overlay(self):
        from unittest.mock import patch
        from translation import main

        for project, locale, text in [
            ("SS14_Workstation", "ru-RU", "ent-Base = прибор"),
            ("SS14_SS220", "ru-RU", "ent-Base = механизм\nent-Other = устройство"),
            ("SS14_SS220", "ru-RU-220", "ent-Other = аппарат"),
            ("SS14_Corvax", "ru-RU", "ent-Other = машина"),
        ]:
            folder = self.root / project / "Resources/Locale" / locale
            folder.mkdir(parents=True)
            (folder / "items.ftl").write_text(text, encoding="utf-8")
        args = ["translation.py", "--project", str(self.project), "--workspace-donors",
                "--output", str(self.out)]
        with patch("sys.argv", args), redirect_stdout(StringIO()):
            self.assertEqual(main(), 0)
        draft = catalog(self.out / "ru-RU")
        self.assertEqual(draft["ent-Base"].fields[""], "прибор")
        self.assertEqual(draft["ent-Other"].fields[""], "аппарат")

    def test_prototype_cycle(self):
        (self.res / "Prototypes/cycle.yml").write_text("- type: entity\n  id: Cycle\n  parent: Cycle\n",
                                                       encoding="utf-8")
        with self.assertRaises(ValueError):
            self.execute(self.out)
        self.assertFalse(self.out.exists())


if __name__ == "__main__":
    unittest.main()

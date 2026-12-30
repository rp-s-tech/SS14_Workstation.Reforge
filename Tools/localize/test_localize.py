import contextlib
import io
import json
import tempfile
import unittest
from pathlib import Path

import localize


class LocalizeTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.base = Path(temp.name)
        self.root = self.base / "new"
        self.output = self.base / "queue.jsonl"
        self.write(self.root, "RobustToolbox/Resources/Locale/en-US", "engine = Engine")

    @staticmethod
    def write(root, directory, text, file="test.ftl"):
        path = root / directory / file
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8-sig")
        return path

    def report(self, *args):
        cli = ["--root", str(self.root), "--output", str(self.output), "--check", *args]
        with contextlib.redirect_stderr(io.StringIO()):
            code = localize.main(cli)
        rows = [json.loads(row) for row in self.output.read_text(encoding="utf-8").splitlines()]
        self.assertEqual(code, int(bool(rows)))
        return {row["key"]: row for row in rows}

    def test_existing_translation_and_multiline_attribute(self):
        self.write(self.root, localize.EN, "# Note\n-key = Term\nitem = New\n    .desc =\n"
                   "{ $n ->\n[one] one\n*[other] many\n}\n")
        existing = self.write(self.root, localize.RU, "-key = Термин\nitem = Вещь", "moved.ftl")
        before = existing.read_bytes()
        rows = self.report()
        self.assertEqual(list(rows), ["-key", "engine", "item", "item.desc"])
        self.assertEqual(rows["item.desc"]["english"], "{ $n ->\n[one] one\n*[other] many\n}")
        self.assertEqual(rows["item"]["reason"], "wrong_path")
        self.assertEqual(rows["item.desc"]["target"], "Resources/Locale/ru-RU/test.ftl")
        self.assertEqual(rows["engine"]["target"], "Resources/Locale/ru-RU/robust-toolbox/test.ftl")
        self.assertEqual(existing.read_bytes(), before)

    def test_field_priority_and_rejected_donors(self):
        source = "a = Window\nb = Hello { $name }\nc = Button\n    .desc = Close"
        self.write(self.root, localize.EN, source)
        first = self.base / "SS14_Workstation"
        second = self.base / "SS14_SS220"
        third = self.base / "SS14_Corvax"
        fourth = self.base / "SS14_CorvaxGoob"
        self.write(first, localize.EN, source.replace("Close", "Delete"))
        self.write(first, localize.RU, "a = Окно\nb = Привет { $x }\nc = Кнопка\n    .desc = Удалить")
        self.write(second, localize.EN, source)
        self.write(second, localize.RU, "a = Меню\nb = Здравствуйте { $name }\nc = Кнопка\n    .desc = Close")
        self.write(third, localize.EN, source)
        self.write(third, localize.RU, "c = Кнопка\n    .desc = Закрыть")
        self.write(fourth, localize.EN, source)
        self.write(fourth, localize.RU, "c = Кнопка\n    .desc = Закрываем")
        rows = self.report()
        self.assertEqual(rows["a"]["suggestion"]["text"], "Окно")
        self.assertEqual(rows["b"]["suggestion"]["donor"], second.name)
        self.assertEqual(rows["b"]["skipped"][first.name], "variables")
        self.assertEqual(rows["c.desc"]["suggestion"]["donor"], third.name)
        self.assertEqual(rows["c.desc"]["skipped"][first.name], "different_or_missing_source")
        self.assertIsNone(rows["engine"]["suggestion"])

    def test_ss220_overlay_precedes_base_without_merging_attributes(self):
        source = "chat = Chat\n    .desc = Open\nmenu = Menu"
        self.write(self.root, localize.EN, source)
        ss220 = self.base / "SS14_SS220"
        self.write(ss220, localize.EN, source)
        self.write(ss220, localize.RU, "chat = Беседа\n    .desc = Войти\nmenu = Меню")
        self.write(ss220, localize.OVERLAY, "chat = Чат")
        self.write(self.base / "SS14_Corvax", localize.EN, source)
        self.write(self.base / "SS14_Corvax", localize.RU, "chat = Обсуждение\n    .desc = Открыть")
        rows = self.report()
        self.assertEqual(rows["chat"]["suggestion"]["text"], "Чат")
        self.assertIn("ru-RU-220/", rows["chat"]["suggestion"]["location"])
        self.assertEqual(rows["menu"]["suggestion"]["text"], "Меню")
        self.assertEqual(rows["chat.desc"]["suggestion"]["donor"], "SS14_Corvax")

    def test_optional_style_comparison_does_not_change_translations(self):
        ss220 = self.base / "SS14_SS220"
        self.write(self.root, localize.EN, "name = Save\nother = Read { $id }")
        target = self.write(self.root, localize.RU, "name = Сохранить\nother = Читать { $id }\n"
                            "ent-Bag = Сумка\n    .desc = Кожаная")
        self.write(self.root, localize.RU / "robust-toolbox", "engine = Движок")
        self.write(ss220, localize.EN, "name = Save\nother = Open")
        self.write(ss220, localize.RU, "name = Сохранить\nother = Открыть\nengine = Движок\n"
                   "ent-Bag = Сумка\n    .desc = Из кожи")
        self.write(ss220, localize.OVERLAY, "name = Записать")
        before = target.read_bytes()
        self.assertEqual(self.report(), {})
        self.output = self.base / "style.jsonl"
        rows = self.report("--compare-ss220")
        self.assertEqual(set(rows), {"name", "other", "ent-Bag.desc"})
        self.assertEqual(rows["name"]["reason"], "ss220_style")
        self.assertEqual(rows["name"]["ss220"]["text"], "Записать")
        self.assertEqual(rows["name"]["ss220"]["english_match"], "same")
        self.assertEqual(rows["other"]["ss220"]["english_match"], "changed")
        self.assertFalse(rows["other"]["ss220"]["same_variables"])
        self.assertEqual(rows["ent-Bag.desc"]["ss220"]["english_match"], "unverified")
        self.assertTrue(all(row["suggestion"] is None for row in rows.values()))
        self.assertEqual(target.read_bytes(), before)

    def test_comparison_requires_ss220(self):
        self.write(self.root, localize.EN, "key = Save")
        with self.assertRaises(SystemExit) as result:
            self.report("--compare-ss220")
        self.assertEqual(result.exception.code, 2)
        self.assertFalse(self.output.exists())

    def test_comparison_preserves_missing_fields_on_initial_import(self):
        self.write(self.root, localize.EN, "key = Save")
        self.write(self.base / "SS14_SS220", localize.EN, "key = Save")
        self.write(self.base / "SS14_SS220", localize.OVERLAY, "key = Сохранить")
        rows = self.report("--compare-ss220")
        self.assertEqual(rows["key"]["reason"], "missing")
        self.assertEqual(rows["key"]["suggestion"]["text"], "Сохранить")

    def test_previous_revision_and_copies(self):
        old = self.base / "old"
        self.write(old, localize.EN, "key = Save")
        self.write(old, "RobustToolbox/Resources/Locale/en-US", "engine = Engine")
        self.write(self.root, localize.EN, "key = Load")
        self.write(self.root, localize.RU, "key = Сохранить")
        self.write(self.root, localize.RU / "robust-toolbox", "engine = Engine")
        rows = self.report("--previous", str(old), "--include-source-copies")
        self.assertEqual(rows["key"]["previous_english"], "Save")
        self.assertEqual(rows["key"]["current"], "Сохранить")
        self.assertEqual(rows["engine"]["reason"], "same_as_english")

    def test_complete_and_no_overwrite(self):
        self.write(self.root, localize.EN, "test =\n    .label = Test")
        self.write(self.root, localize.RU, "test =\n    .label = Проверка")
        self.write(self.root, localize.RU / "robust-toolbox", "engine = Движок")
        self.assertEqual(self.report(), {})
        self.output.write_bytes(b"keep")
        with self.assertRaises(SystemExit) as result:
            self.report()
        self.assertEqual(result.exception.code, 2)
        self.assertEqual(self.output.read_bytes(), b"keep")

    def test_ambiguous_source(self):
        self.write(self.root, localize.EN, "engine = Different")
        with self.assertRaises(SystemExit) as result:
            self.report()
        self.assertEqual(result.exception.code, 2)
        self.assertFalse(self.output.exists())

    def test_missing_engine(self):
        self.root = self.base / "partial"
        self.write(self.root, localize.EN, "content = Test")
        with self.assertRaises(SystemExit) as result:
            self.report()
        self.assertEqual(result.exception.code, 2)
        self.assertFalse(self.output.exists())


if __name__ == "__main__":
    unittest.main()

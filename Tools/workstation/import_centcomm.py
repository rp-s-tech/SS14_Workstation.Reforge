"""Rebuild the standalone Workstation Central Command grid (requires PyYAML).

Run python Tools/workstation/import_centcomm.py [path/to/_RPSX/centcomm.yml].
No build-time dependency on the donor tree. The normalized input is pinned because
locations, children and docking assignments below are tied to the source UIDs.
"""
import argparse
import hashlib
import re
from collections import defaultdict
from pathlib import Path

import yaml


ROOT = Path(__file__).resolve().parents[2]
DONOR = ROOT.parent / "SS14_Workstation/Resources/Maps/_RPSX/centcomm.yml"
DESTINATION = ROOT / "Resources/Maps/Workstation/centcomm.yml"
SOURCE_SHA256 = "87baac02b75af20f3e5948abe393cd0ec9307fc2720c85b03361110da3699225"

# The old banking components have no equivalent. The ATMs have no contained items.
REMOVE = {"ComputerBankATM", "ComputerWallmountBankATM"}
# The old grid saved runtime actions without Action.Container. Reforge creates
# and binds these from each item's prototype on MapInit.
REMOVE.update({"ActionToggleInternals", "ActionToggleJetpack", "ActionToggleLight"})

# Keep the old UIDs, including every item in storage and the library bookshelf.
PROTOTYPES = {
    "CCOConsole": "WorkstationCentComConsole",
    "CentcomComputerComms": "WorkstationCentComConsole",
    "SpawnPointSpCCO": "SpawnPointWorkstationCentComOperator",
    "POCCPDA": "CentcomPDA",
    "POCCPen": "PenCentcom",
    "RubberStampPOCC": "RubberStampCentcom",
    "PrintedDocumentSentence": "PaperOffice",
    "PrinterDoc": "PaperBin20",
    "ChairCarp": "ChairOfficeDark",
    "FoodBakedVulpkaninPlate": "FoodCakeChocolate",
    "ShippingContainerGorlex": "CrateGenericSteel",
    "ShippingContainerGorlexRed": "CrateGenericSteel",
    "ShippingContainerInterdyne": "CrateGenericSteel",
    **{f"PottedPlantAlt{i}": f"PottedPlant{i}" for i in (1, 2, 3, 4, 7)},
    "ClothingBackpackCentComm": "ClothingBackpack",
    "ClothingBackpackDuffelCentComm": "ClothingBackpackDuffel",
    "ClothingBackpackMilitarySatchel": "ClothingBackpackSatchelSecurity",
    "ClothingBackpackSatchelCentComm": "ClothingBackpackSatchel",
    "ClothingBackpackSatchelPOCC": "ClothingBackpackSatchel",
    "ClothingBeltSheathPOCCFilled": "ClothingBeltSheathFilled",
    "ClothingHandsGlovesCentcomNaval": "ClothingHandsGlovesColorWhite",
    "ClothingHandsGlovesPOCC": "ClothingHandsGlovesColorBlack",
    "ClothingHeadBeretPOCCBeret": "ClothingHeadHatBeretCommand",
    "ClothingHeadCapCentcomBlack": "ClothingHeadHatCentcom",
    "ClothingHeadCapCentcomNaval": "ClothingHeadHatCentcomcap",
    "ClothingHeadCapPOCC": "ClothingHeadHatCentcom",
    "ClothingHeadHatBeretCentcomNaval": "ClothingHeadHatBeretCommand",
    "ClothingHeadsetAltPOCC": "ClothingHeadsetAltCentCom",
    "ClothingNakidPOCC": "ClothingNeckCloakCentcom",
    "ClothingNeckCloakCentcomAdmiral": "ClothingNeckCloakCentcom",
    "ClothingNeckCloakCentcomBlack": "ClothingNeckCloakCentcom",
    "ClothingNeckNanoTrasenPin": "ClothingNeckGoldmedal",
    "ClothingNeckPOCC": "ClothingNeckScarfStripedCentcom",
    "ClothingNeckSyndicakePin": "ClothingNeckAllyPin",
    "ClothingOuterArmorCentcomCarapace": "ClothingOuterArmorCentcommCarapace",
    "ClothingOuterCoatCentComme": "ClothingOuterWinterCentcom",
    "ClothingOuterHardsuitCBURNLeader": "ClothingOuterHardsuitCBURN",
    "ClothingShoesBootsCombatPOCC": "ClothingShoesBootsCombat",
    "ClothingShoesCentcomBlack": "ClothingShoesColorBlack",
    "ClothingShoesGreenLizardskin": "ClothingShoesColorGreen",
    "ClothingShoesSchoolWhite": "ClothingShoesColorWhite",
    "ClothingUniformJumpskirtCentcomOfficer": "ClothingUniformJumpskirtCentcomFormalDress",
    "ClothingUniformJumpskirtCentcomOfficial": "ClothingUniformJumpskirtCentcomFormalDress",
    "ClothingUniformJumpskirtElegantMaid": "ClothingUniformJumpskirtTacticalMaid",
    "ClothingUniformJumpskirtSchool": "ClothingUniformJumpskirtColorDarkBlue",
    "ClothingUniformJumpsuitCentcomAdmiral": "ClothingUniformJumpsuitCentcomFormal",
    "ClothingUniformJumpsuitCentcomOfficerBlack": "ClothingUniformJumpsuitCentcomOfficer",
    "ClothingUniformJumpsuitPOCC": "ClothingUniformJumpsuitCentcomOfficial",
    "BookBSS": "BookSecurity",
    "BookClones": "BookMedicalOfficer",
    "BookConarex": "BookEngineersHandbook",
    "BookDAM": "BookMedicalReferenceBook",
    "BookExpensiveCrystal": "BookInspiration",
    "BookFaks": "BookSpaceLaw",
    "BookFamalis": "BookWorld",
    "BookGefest": "BookSun",
    "BookGior": "BookMap",
    "BookGrav": "BookScientistsGuidebook",
    "BookHalifat": "BookTemple",
    "BookImplants": "BookMorgue",
    "BookMBS1": "BookIanCity",
    "BookMBS2": "BookIanOcean",
    "BookMirt": "BookNames",
    "BookNakamura": "BookJanitorTale",
    "BookNooc": "BookTruth",
    "BookPetr": "BookRufus",
    "BookRedspace": "BookWatched",
    "BookSNK": "BookAurora",
    "BookSaibasan": "BookEarth",
    "BookScaf": "BookHowToSurvive",
    "BookShips": "BookSpaceEncyclopedia",
    "BookUSSP": "BookTheBookOfControl",
    "BookUmpor": "BookJourney",
    "BookUnath1": "BookIanDesert",
    "BookUnath2": "BookIanMountain",
    "BookVitz": "BookPossum",
    "BookZP": "BookIanArctic",
}

# Operators arrive beside their consoles. Keep response markers clear of the
# cryopods, the janitor's suit locker and one another.
POSITIONS = {
    8436: "89.5,64.5", 8437: "73.5,86.5",
    4400: "21.5,88.5", 4401: "17.5,88.5", 4402: "18.5,88.5",
    4403: "19.5,88.5", 4404: "20.5,88.5",
    4410: "33.5,88.5", 4411: "41.5,87.5", 4412: "32.5,88.5", 4413: "31.5,88.5",
    4416: "30.5,88.5", 4417: "29.5,89.5",
}
EAST_CAMERAS = {8568, 8569, 8638, 8636}
WEST_CAMERAS = {8585, 8598, 8583, 8605}
BEACONS = {
    3695: "lounge",
    3696: "aux-dock",
    3697: "atrium",
    3698: "dining",
    3699: "restroom",
    3710: "checkpoint",
    3711: "officer-office",
    3712: "chief-office",
    3713: "conference",
    3714: "quarters",
    3715: "cc-restroom",
    3721: "workshop",
    3727: "medical",
    3732: "interrogation",
    3733: "canteen",
    3734: "engineer",
    3735: "cburn",
    3736: "ert",
    3737: "leader",
    3738: "briefing",
    3739: "representative",
    3740: "janitor",
    3742: "stage",
    3744: "supply",
    3746: "servers",
}
PAPERS = {
    7: "special",
    9: "emergency",
    10: "request",
    621: "neutralize",
    622: "evacuate",
    623: "guard",
    624: "destroy",
    625: "repair",
    3579: "fire",
    7176: "blank",
}
WARPS = {10284: "syndie", 10285: "centcom", 10286: "station"}
STAMPS = {
    "НШЦК": "chief-of-staff",
    "ХУЙНЯ, ПЕРЕДЕЛЫВАЙ": "revise",
    "ПОСЛЕ ПРОЧТЕНИЯ СЖЕЧЬ": "burn",
    "СОВЕРШЕННО СЕКРЕТНО": "secret",
    "Магистрат": "magistrate",
    "ДОРАБОТАТЬ ДОКУМЕНТ": "revise",
    "Офицер СпецОпераций": "officer",
    "ДСО": "department",
    "Командование ССО": "command",
}


def adapt_entity(uid, body, solutions):
    # A single solution now lives directly on the owner. Keeping the old slot
    # would import it twice and overwrite the liquid on MapInit.
    if uid in solutions:
        body = re.sub(r"    - type: SolutionContainerManager\n      solutions: null\n"
                      r"      containers:\n      - \w+\n", lambda _: solutions[uid], body)
        body = re.sub(r"        solution@\w+: !type:ContainerSlot\n"
                      r"(?:          (?:showEnts|occludes): \w+\n)*          ent: \d+\n", "", body)
        body = re.sub(r"    - type: ContainerContainer\n      containers:\n(?!        )", "", body)

    if "RatvarGear:" in body:
        # These were the only two slots of the old clockwork APC extension.
        # Drop only the empty pair, leaving the current APC prototype in charge.
        body = re.sub(
            r"    - type: ContainerContainer\n      containers:\n"
            r"(?:        (?:RatvarGear|GearSlot): !type:ContainerSlot\n"
            r"          showEnts: False\n          occludes: True\n          ent: null\n){2}"
            r"    - type: ItemSlots\n", "", body)

    if "toggleActionEntity:" in body:
        body = re.sub(r"    - type: (GasTank|Jetpack|HandheldLight)\n      toggleActionEntity: \d+\n", "", body)
        body = body.replace("    - type: ActionsContainer\n", "")
        # Keep unrelated slots (the lamps also have cell_slot).
        body = re.sub(r"        actions: !type:Container\n(?:          .+\n)+", "", body)
        body = re.sub(r"    - type: ContainerContainer\n      containers:\n(?!        )", "", body)

    # Reverse device links moved to their own component. DeviceList.devices
    # still holds the corresponding forward links.
    body = body.replace("    - type: DeviceNetwork\n      deviceLists:",
                        "    - type: LinkedDeviceNetwork\n      deviceLists:")
    body = re.sub(r"      containerName: (food|spray|tank)\n", "", body)
    if "stampedName:" in body:
        for label, key in STAMPS.items():
            body = body.replace(f"stampedName: {label}\n", f"stampedName: ws-centcom-map-stamp-{key}\n")

    if uid == 1:
        body = body.replace("path: Audio/Effects/alert.ogg", "path: /Audio/Effects/alert.ogg")
        body = body.replace("name: Станция ЦентКом", "name: Central Command")
        body = body.replace("    - type: Gravity\n",
                            "    - type: BecomesStation\n      id: centcomm\n    - type: Gravity\n")
        body = re.sub(r"(id: WoodTrimThin\w+)White\n", r"\1\n", body)
        body = body.replace("id: cyr_g\n", "id: g\n")
    elif uid == 202:
        body = body.replace("/Maps/Corvax/Shuttles/passenger_corvaxcentcomm.yml",
                            "/Maps/Shuttles/arrivals.yml")
    elif uid == 206:
        body = body.replace("/Maps/Corvax/Shuttles/ert_corvaxcentcomm.yml",
                            "/Maps/Shuttles/AdminSpawn/ERT-Small-Base.yml")
    elif uid == 3325:
        # DefibrillatorCompact takes the current charge policy from its prototype.
        body = body.replace("    - type: PowerCellDraw\n      canUse: True\n      canDraw: True\n", "")
    elif uid == 4421:
        body = body.replace("name: Центком\n", "faxNameId: ws-maps-fax-centcomm\n")
    elif uid == 4422:
        body = body.replace("name: Техподдержка СиндиЛенда\n", "faxNameId: ws-centcom-map-syndie-fax\n")
    elif uid == 6929:
        body = body.replace("currentLabel: Центком\n", "localizedLabel: ws-maps-fax-centcomm\n")
    elif uid in BEACONS:
        body = re.sub(r"      text: .+\n", f"      defaultText: ws-centcom-map-beacon-{BEACONS[uid]}\n", body)
    elif uid in WARPS:
        body = re.sub(r"      location: .+\n", f"      location: ws-centcom-map-warp-{WARPS[uid]}\n", body)
    elif uid in PAPERS:
        body = re.sub(r"(?m)^      content: .+\n(?:^        .*\n|^\n)*",
                      f"      content: ws-centcom-map-paper-{PAPERS[uid]}\n", body)
        body = body.replace("Руководство по разморозке ОБР", "Порядок вызова ОБР")
    elif uid in {6989, 6990, 6991, 6993, 6994}:
        # Keep the actual barracks lights and door controls. Only administrators
        # may dispatch a team now, via the request made at the console.
        body = re.sub(r"        (?:4399|440\d|441[0-7]):\n        - - Pressed\n          - Trigger\n", "", body)
    elif uid == 7235:
        body = re.sub(r"      notificationPrefix: .+\n", "      notificationPrefix: ws-centcom-map-phone-prefix\n", body)
        body = re.sub(r"      sentMessage: .+\n", "      sentMessage: ws-centcom-map-phone-sent\n", body)
    elif uid in EAST_CAMERAS | WEST_CAMERAS:
        side = "восток" if uid in EAST_CAMERAS else "запад"
        body = re.sub(r"(?m)^(      id: .+)$", rf"\1 ({side})", body)
    elif 4399 <= uid <= 4417:
        # The response system now controls spawning and naming.
        body = re.sub(r"    - type: SpawnOnTrigger\n      proto: .+\n", "", body)
        body = re.sub(r"    - type: MetaData\n      name: .+\n", "", body)

    if uid in POSITIONS:
        body = re.sub(r"      pos: .+\n", f"      pos: {POSITIONS[uid]}\n", body)
    return body


def convert(source):
    text = source.read_text(encoding="utf-8-sig")
    if hashlib.sha256(text.encode()).hexdigest() != SOURCE_SHA256:
        raise ValueError("Unexpected source map. Review UID assignments before migrating this revision.")

    # Preserve Robust's custom tags, scalar spelling and base64 chunks verbatim.
    # Only the tile name table needs mapping. All wood variants use variant 0.
    header, *groups = text.removesuffix("...\n").split("\n- proto: ")
    header = re.sub(r"FloorWood(?:Chess|Parquet)(?:Light|Dark|Black|Red)", "FloorWoodTile", header)
    header = re.sub(r"(FloorWood(?:Large)?)(?:Light|Dark|Black|Red)", r"\1", header)
    migrations = yaml.safe_load((ROOT / "Resources/migration.yml").read_bytes())
    solutions = {}
    for match in re.finditer(r"    - type: Solution\n      solution:\n"
                             r"(        maxVol: \d+\n)        name: (\w+)\n"
                             r"(        reagents:\n(?:        .+\n)+?)"
                             r"    - type: ContainedSolution\n      containerName: \2\n      container: (\d+)\n", text):
        volume, name, reagents, owner = match.groups()
        solutions[int(owner)] = f"    - type: Solution\n      id: {name}\n      solution:\n{volume}{reagents}"
    if set(solutions) != {2, 4, 7, 10}:
        raise ValueError("Check legacy single-solution containers")
    converted = defaultdict(list)
    for group in groups:
        proto, entries = group.split("\n  entities:\n", 1)
        if proto in REMOVE:
            continue
        target = PROTOTYPES.get(proto, migrations.get(proto, proto))
        if not target:
            raise ValueError(f"No replacement defined for {proto}")
        for body in re.split(r"(?m)(?=^  - uid: )", entries.strip("\n") + "\n"):
            if not body:
                continue
            uid = int(body.split("\n", 1)[0].split(": ")[1])
            if uid in {3, 5, 8, 11}:  # Single solutions moved to their owners.
                continue
            if uid in {6995, 6996, 6998}:  # Only triggered obsolete spawn actions.
                continue
            # Replace the arrivals hall's old document printer on an APC cable.
            destination = "WorkstationArtifactIntake" if uid == 7651 else target
            converted[destination].append(adapt_entity(uid, body, solutions))

    count = sum(map(len, converted.values()))
    header = re.sub(r"entityCount: \d+", f"entityCount: {count}", header)
    result = header + "\n" + "".join(
        f"- proto: {proto}\n  entities:\n" + "".join(entries)
        for proto, entries in sorted(converted.items())
    ) + "...\n"
    if re.search(r"(?m)^(?:- proto: ActionToggle|    - type: ActionsContainer|"
                 r"      toggleActionEntity:|        (?:actions|RatvarGear|GearSlot):)", result):
        raise ValueError("Unmigrated action or obsolete container in the imported grid")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, nargs="?", default=DONOR)
    parser.add_argument("--output", type=Path, default=DESTINATION, help="Destination for review or import")
    args = parser.parse_args()
    result = convert(args.source)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(result.encode("utf-8"))

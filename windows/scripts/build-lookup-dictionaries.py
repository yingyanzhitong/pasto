#!/usr/bin/env python3
"""Build the two read-only lookup databases from local upstream archives."""

import argparse
import gzip
import re
import sqlite3
import tarfile
import unicodedata
from pathlib import Path, PurePosixPath


def lookup_key(value):
    value = unicodedata.normalize("NFKC", value).replace("’", "'")
    return " ".join(value.lower().split())


def build_english(archive_path, result):
    positions = ("noun", "verb", "adj", "adv")
    with tarfile.open(archive_path, "r:gz") as archive, sqlite3.connect(result) as connection:
        members = {PurePosixPath(member.name).name: member for member in archive.getmembers() if member.isfile()}
        connection.executescript("""
            CREATE TABLE sense (pos INTEGER, id INTEGER, gloss TEXT NOT NULL, PRIMARY KEY(pos, id)) WITHOUT ROWID;
            CREATE TABLE word (term TEXT, pos INTEGER, rank INTEGER, id INTEGER NOT NULL,
                PRIMARY KEY(term, pos, rank)) WITHOUT ROWID;
            CREATE TABLE exception (term TEXT, pos INTEGER, lemma TEXT, PRIMARY KEY(term, pos, lemma)) WITHOUT ROWID;
        """)

        def read_data(name):
            with archive.extractfile(members[name]) as source:
                for line in source:
                    if line.strip() and not line.startswith(b" "):
                        yield line.decode("utf-8").strip()

        for pos, suffix in enumerate(positions):
            for line in read_data("data." + suffix):
                fields, gloss = line.split("|", 1)
                connection.execute("INSERT INTO sense VALUES (?, ?, ?)", (pos, int(fields.split()[0]), gloss.strip()))
            for line in read_data("index." + suffix):
                term, _, count, pointers, *fields = line.split()
                offsets = fields[int(pointers) + 2:]
                assert len(offsets) == int(count), term
                connection.executemany("INSERT OR IGNORE INTO word VALUES (?, ?, ?, ?)", (
                    (lookup_key(term.replace("_", " ")), pos, rank, int(offset))
                    for rank, offset in enumerate(offsets)
                ))
            for line in read_data(suffix + ".exc"):
                term, *lemmas = line.split()
                connection.executemany("INSERT OR IGNORE INTO exception VALUES (?, ?, ?)", (
                    (lookup_key(term.replace("_", " ")), pos, lookup_key(lemma.replace("_", " "))) for lemma in lemmas
                ))
        connection.commit()
        connection.execute("VACUUM")


def build_chinese(archive_path, result):
    pattern = re.compile(r"^([^ ]+) ([^ ]+) \[([^\]]+)\] /(.+)/$")
    with gzip.open(archive_path, "rt", encoding="utf-8-sig") as archive, sqlite3.connect(result) as connection:
        connection.executescript("""
            CREATE TABLE entry (id INTEGER PRIMARY KEY, reading TEXT NOT NULL, gloss TEXT NOT NULL);
            CREATE TABLE word (term TEXT, id INTEGER, PRIMARY KEY(term, id)) WITHOUT ROWID;
        """)
        for number, line in enumerate(archive, 1):
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            parsed = pattern.fullmatch(line)
            if parsed is None:
                raise ValueError(f"Unrecognized CC-CEDICT entry at line {number}")
            traditional, simplified, reading, gloss = parsed.groups()
            connection.execute("INSERT INTO entry VALUES (?, ?, ?)", (number, reading, gloss))
            connection.executemany("INSERT INTO word VALUES (?, ?)", (
                (term, number) for term in sorted({lookup_key(traditional), lookup_key(simplified)})
            ))
        connection.commit()
        connection.execute("VACUUM")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--wordnet", type=Path, required=True)
    parser.add_argument("--cedict", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for name, archive, build in (
        ("english.sqlite", args.wordnet, build_english),
        ("chinese.sqlite", args.cedict, build_chinese),
    ):
        result = args.output / name
        scratch = result.with_suffix(".tmp")
        scratch.unlink(missing_ok=True)
        try:
            build(archive, scratch)
            scratch.replace(result)
        finally:
            scratch.unlink(missing_ok=True)


if __name__ == "__main__":
    main()

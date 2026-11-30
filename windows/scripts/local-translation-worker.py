#!/usr/bin/env python3
"""Translate UTF-8 JSON lines using local Argos models and CTranslate2."""

import json
import re
import sys
from pathlib import Path

import ctranslate2
import sentencepiece


MODEL_DIRECTORIES = {
    ("en", "zh"): "translate-en_zh-1_9",
    ("zh", "en"): "translate-zh_en-1_9",
}
MAX_TEXT_LENGTH = 16_000
MAX_SEGMENT_TOKENS = 192
LINE_BREAKS = re.compile(r"(\r\n|\r|\n)")
SENTENCE_END = frozenset(".!?。！？")


def segment_tokens(tokens):
    start = 0
    while len(tokens) - start > MAX_SEGMENT_TOKENS:
        limit = start + MAX_SEGMENT_TOKENS
        end = next((
            index for index in range(limit, limit - 48, -1)
            if tokens[index - 1][-1:] in SENTENCE_END
        ), limit)
        yield tokens[start:end]
        start = end
    if start < len(tokens):
        yield tokens[start:]


class Translator:
    def __init__(self, models):
        self.models = models
        self.current = None

    def translate(self, source, target, text):
        if (source, target) not in MODEL_DIRECTORIES:
            raise ValueError("unsupported language pair")
        if len(text) > MAX_TEXT_LENGTH:
            raise ValueError("text too long")
        if not text.strip():
            return text
        pair = (source, target)
        if self.current is None or self.current[0] != pair:
            self.current = None
            directory = self.models / MODEL_DIRECTORIES[pair]
            tokenizer = sentencepiece.SentencePieceProcessor(model_file=str(directory / "sentencepiece.model"))
            model = ctranslate2.Translator(str(directory / "model"), device="cpu", inter_threads=1, intra_threads=2)
            self.current = pair, tokenizer, model
        _, tokenizer, model = self.current

        parts = LINE_BREAKS.split(text)
        for index in range(0, len(parts), 2):
            if not parts[index].strip():
                continue
            tokens = tokenizer.encode(parts[index], out_type=str)
            if not tokens:
                continue
            result = model.translate_batch(
                list(segment_tokens(tokens)), beam_size=2, max_batch_size=4, max_decoding_length=384,
            )
            translated = [tokenizer.decode(item.hypotheses[0]).replace("▁", " ").strip() for item in result]
            parts[index] = (" " if target == "en" else "").join(translated)
        result = "".join(parts)
        return re.sub(r"[ \t]+(?=[，。！？；：、])", "", result) if target == "zh" else result


def main():
    if len(sys.argv) != 2:
        raise SystemExit("usage: local-translation-worker.py MODEL_DIRECTORY")
    translator = Translator(Path(sys.argv[1]))
    for line in sys.stdin.buffer:
        try:
            request = json.loads(line)
            source = request["source"]
            target = request["target"]
            text = request["text"]
            if (not all(isinstance(value, str) for value in (source, target, text))
                    or (source, target) not in MODEL_DIRECTORIES or len(text) > MAX_TEXT_LENGTH):
                raise ValueError("expected strings")
        except (KeyError, TypeError, ValueError):
            response = {"error": "invalid_request"}
        else:
            try:
                response = {"text": translator.translate(source, target, text)}
            except (OSError, RuntimeError, ValueError):
                response = {"error": "translation_failed"}
        print(json.dumps(response), flush=True)


if __name__ == "__main__":
    main()

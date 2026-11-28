"""
Trailer voice-over (Branding/Video/voiceover-script.md): reads the six lines with MeloTTS's English voices, all from
the local files in Tools/models (nothing is downloaded). Only the English reader is loaded; the other languages'
modules are stubbed out, so their extra packages aren't needed.

    Tools/Python310/python.exe Tools/voiceover/make_voice.py samples   -> one sample sentence in every English voice,
                                                                         normal and deepened, in Tools/voiceover/samples
    Tools/Python310/python.exe Tools/voiceover/make_voice.py lines EN-BR 0.92 -3
                                                                      -> the six lines in that voice, speed and pitch
                                                                         shift (semitones), in Assets/_Game/Audio/Voice
"""
import os
import sys
import types

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
PROJECT = os.path.dirname(TOOLS)
MODELS = os.path.join(TOOLS, "models")
sys.path.insert(0, os.path.join(TOOLS, "MeloTTS"))

# The other languages' text modules pull in Chinese/Japanese/Korean packages: stand-ins are enough for English
def _not_english(*args, **kwargs):
    raise RuntimeError("only English is set up")


for lang in ("chinese", "japanese", "chinese_mix", "korean", "french", "spanish",
             "chinese_bert", "japanese_bert", "spanish_bert", "french_bert"):
    stand_in = types.ModuleType("melo.text." + lang)
    stand_in.get_bert_feature = _not_english  # get_bert() imports every language's one, then uses only English's
    sys.modules["melo.text." + lang] = stand_in


def distribute_phone(n_phone, n_word):  # the one thing english.py borrows from japanese.py (same code)
    phones_per_word = [0] * n_word
    for _ in range(n_phone):
        phones_per_word[phones_per_word.index(min(phones_per_word))] += 1
    return phones_per_word


sys.modules["melo.text.japanese"].distribute_phone = distribute_phone

os.environ["MELO_BERT"] = os.path.join(MODELS, "bert-base-uncased")  # the local copy (english.py reads it)
os.environ["HF_HUB_OFFLINE"] = "1"  # never fetch anything
os.environ["TRANSFORMERS_OFFLINE"] = "1"

import librosa  # noqa: E402
import soundfile  # noqa: E402
from melo.api import TTS  # noqa: E402

LINES = [
    ("vo_01_pour", "Pour yourself a cup. Take your time."),  # "pour a cup" could be heard as "poor cup"
    ("vo_02_town", "A quiet town."),
    ("vo_03_name", "One name."),
    ("vo_04_breathe", "Breathe in..."),
    ("vo_05_shot", "One calm shot."),
    ("vo_06_title", "Tea and Cross Hairs."),  # as one word the reader said "cross-shirz"
    # Trailer v3 (28 Nov 2026): the comic moments
    ("vo_07_almost", "Well... Almost."),
    ("vo_08_surprise", "And the odd surprise."),
]


def load():
    melo_dir = os.path.join(MODELS, "MeloTTS-English")
    return TTS(language="EN", device="cpu", use_hf=False,
               config_path=os.path.join(melo_dir, "config.json"), ckpt_path=os.path.join(melo_dir, "checkpoint.pth"))


def say(model, speaker, text, path, speed=0.9, semitones=0.0):
    model.tts_to_file(text, model.hps.data.spk2id[speaker], path, speed=speed, quiet=True)
    if semitones:
        audio, rate = librosa.load(path, sr=None)
        audio = librosa.effects.pitch_shift(audio, sr=rate, n_steps=semitones)
        soundfile.write(path, audio, rate)
    louder(path)


def louder(path, peak_db=-1.0):
    """As loud as the file can be without clipping: its loudest moment at -1 dB (the reader leaves it at -6 to -9)."""
    audio, rate = soundfile.read(path)
    top = max(abs(audio.max()), abs(audio.min()))
    if top > 0:
        soundfile.write(path, audio * (10 ** (peak_db / 20) / top), rate)


def samples():
    model = load()
    out = os.path.join(HERE, "samples")
    os.makedirs(out, exist_ok=True)
    text = "A quiet town. One name. One calm shot."
    for speaker in list(model.hps.data.spk2id.keys()):
        for semitones in (0, -3, -5):
            name = f"{speaker}_{'normal' if semitones == 0 else f'deeper{-semitones}'}.wav"
            say(model, speaker, text, os.path.join(out, name), semitones=semitones)
            print("[VO]", name)


def lines(speaker, speed, semitones, only=None):
    """All six lines, or only those whose file name contains `only` (the others stay as they are)."""
    model = load()
    out = os.path.join(PROJECT, "Assets", "_Game", "Audio", "Voice")
    os.makedirs(out, exist_ok=True)
    for name, text in LINES:
        if only and only not in name:
            continue
        path = os.path.join(out, name + ".wav")
        say(model, speaker, text, path, speed=speed, semitones=semitones)
        print("[VO]", name, round(librosa.get_duration(filename=path), 2), "s")


if __name__ == "__main__":
    if sys.argv[1] == "samples":
        samples()
    elif sys.argv[1] == "louder":  # the lines already made, louder, without re-reading them
        for name, _ in LINES:
            louder(os.path.join(PROJECT, "Assets", "_Game", "Audio", "Voice", name + ".wav"))
            print("[VO] louder", name)
    else:
        lines(sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), sys.argv[5] if len(sys.argv) > 5 else None)

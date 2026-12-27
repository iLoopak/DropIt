"""Verify the approved PNG and five optional imported voice assets."""
import array
import hashlib
import io
from pathlib import Path
import struct
import sys
import wave


ROOT = (
    Path(__file__).resolve().parents[2]
    / "Game/Assets/DropIt/Resources/DropIt/WorkshopGuide"
)
CLIPS = {
    "guide_intro": (195840, "2eb4ce508441d22ff2d92722bbc65ad297de61b912fa1450a0980cfdfed4a2aa",
                   "8c247c7ac5c05c8ea0eedfb63d0c90b8"),
    "impulse_ready": (188160, "c55bfe618d4163606084f7dccecd0848cc6e62c229e5798a42f31784fc61218e",
                   "43113e92b5765711835cc7e7eb05612c"),
    "raz_ready": (184320, "39290c3e36de725bac479f8f435191cdc4f64faa1c8c414888240f88ac41cc3c",
                   "23ece04819275f19a87052eba0d51356"),
    "service_break": (92160, "ed9ab6c503021deade8b84b631c9fe0296ddbec0bf4be87ec4a0dd5365da23b5",
                   "c7285cfb4c6d5bbb97fb177eec979d2e"),
    "service_ready": (157440, "cfcf6762f269d656ea989e9b486a714b34170825c477fee2dd6129aca4209021",
                   "e2f4bff99fcf5e2ba770a8c023629bf9"),
}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def main():
    portrait = (ROOT / "Servisacka.png").read_bytes()
    require(sha(portrait) == "e0ca29f703eac3009d3c418534667fddc03a243bcc8b62501aca12a7d6d4a36c",
            "portrait is not the approved cutout")
    require(portrait[:8] == b"\x89PNG\r\n\x1a\n" and portrait[12:16] == b"IHDR"
            and struct.unpack(">IIBB", portrait[16:26]) == (512, 416, 8, 6), "portrait must be 512 × 416 RGBA")
    voice = ROOT / "Voice"
    require({p.stem for p in voice.glob("*.wav")} == set(CLIPS), "unexpected optional speech key")
    for key, (frames, checksum, importer_guid) in CLIPS.items():
        name = f"{key}.wav"
        wavfile = (voice / name).read_bytes()
        require(sha(wavfile) == checksum, f"{key}: changed WAV bytes")
        with wave.open(io.BytesIO(wavfile), "rb") as wav:
            require((wav.getnchannels(), wav.getsampwidth(), wav.getframerate(),
                    wav.getnframes(), wav.getcomptype()) == (1, 2, 48000, frames, "NONE"),
                    f"{key}: wrong PCM format or duration")
            samples = array.array("h", wav.readframes(frames))
        if sys.byteorder != "little":
            samples.byteswap()
        require(len(samples) == frames and 0 < max(map(abs, samples)) < 32767, f"{key}: missing/silent/clipped PCM")
        require(abs(samples[0]) < 64 and abs(samples[-1]) < 64, f"{key}: abrupt PCM boundary")
        meta = (voice / (name + ".meta")).read_text()
        require(f"guid: {importer_guid}\n" in meta, f"{key}: existing Unity import GUID changed")
        require("  forceToMono: 0\n" in meta and "    compressionFormat: 0\n" in meta
                and "    sampleRateSetting: 0\n" in meta, f"{key}: unexpected Unity import settings")
    print("PASS exact approved 512 × 416 RGBA cutout and five Elara 48 kHz mono PCM WAVs with preserved import identities; no timed-prompt clip.")


if __name__ == "__main__":
    main()

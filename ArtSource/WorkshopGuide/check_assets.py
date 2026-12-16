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
    "guide_intro": (192000, "0521ed0609ce2d6a1b8718e2a46aae9583255d6fc4a9197f02f8ff5ba56af88d"),
    "impulse_ready": (192000, "e6705a97d56891f15c12c2b606bcc2c8fd297a151d536eb258720c4fde74a0df"),
    "raz_ready": (184320, "aaaddb2c41d01d828cba63891d1dbb6d535d17b17468be30c7153c543455ee84"),
    "service_break": (88320, "3d03507e7f56e996584302e59271aebf7ab7513ccaa6741cadd2790674f092dc"),
    "service_ready": (157440, "28469a3ae4eb74f1a3a78e204e9f0981470ffdc2c6d315868219b67101716049"),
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
    for key, (frames, checksum) in CLIPS.items():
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
        meta = (voice / (name + ".meta")).read_text()
        require("  forceToMono: 0\n" in meta and "    compressionFormat: 0\n" in meta
                and "    sampleRateSetting: 0\n" in meta, f"{key}: unexpected Unity import settings")
    print("PASS exact approved 512 × 416 RGBA cutout and five 48 kHz mono PCM WAVs; no timed-prompt clip.")


if __name__ == "__main__":
    main()

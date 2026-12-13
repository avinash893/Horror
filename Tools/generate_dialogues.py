import os
import sys
import math
import wave
import struct
import shutil
import subprocess
import urllib.request
import json
import time
import random

OUT_DIR = r"C:\Users\avina\Desktop\cGames\Horror\Assets\Audio\Dialogue"
os.makedirs(OUT_DIR, exist_ok=True)
FFMPEG = shutil.which("ffmpeg") or r"C:\Users\avina\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-8.1-full_build\bin\ffmpeg.EXE"
GEMINI_API = shutil.which("gemini-api")

DIALOGUES = [
    ("01_captain_intro", "captain", "Go, son. Prove yourself. Survive these four days in the quarantine zone, and you'll be ready to walk into the real war."),
    ("02_captain_club", "captain", "Listen up. You can't fight all of them bare-handed. Check the nearby Police Armory for weapons, and head to The Rusty Club, you'll find alcohol inside. Combine a bottle, rag, and lighter to craft a Molotov."),
    ("03_recruit_chain", "recruit", "There must be something important inside of this zombie chain... I need to burn through them with a Molotov to break out."),
    ("04_recruit_chain_burned", "recruit", "The chain is burning! Now I just have to survive the wave until dawn to push past the border."),
    ("05_captain_day2", "captain", "Day two morning warning! Fast runners are swarming the valley, they move faster than you. Use hiding lockers, grab supplies, and burn down the infected Factory House."),
    ("06_captain_day3", "captain", "Day three warning! Volatile blast zombies are moving in, those things explode on contact. Keep your distance, use guns from the armory, and don't let them close in."),
    ("07_captain_day4", "captain", "Final day, son! All variants are converging, sprinters, bombers, and heavy brutes. Survive this wave and make it to the Extraction Dock!"),
    ("08_captain_victory", "captain", "You did it, son. Four days in hell and you're still standing. Welcome to the real war."),
]


def load_gemini_key():
    if os.environ.get("GEMINI_API_KEY"):
        return os.environ["GEMINI_API_KEY"]
    gk = r"C:\Users\avina\.gemini\config\gemini_keys.txt"
    if os.path.exists(gk):
        for line in open(gk, encoding="utf-8", errors="ignore"):
            line = line.strip()
            if line and not line.startswith("#") and line.startswith("AQ."):
                return line
    return None


def try_elevenlabs(text, role, out_raw):
    api_key = os.environ.get("ELEVENLABS_API_KEY")
    if not api_key:
        return False
    voice_id = "29vD33N1CtxCmqQRPOHJ" if role == "captain" else "TxGEqnHWrfWFTfGW9XjX"
    url = f"https://api.elevenlabs.io/v1/text-to-speech/{voice_id}"
    payload = json.dumps({
        "text": text,
        "model_id": "eleven_monolingual_v1",
        "voice_settings": {"stability": 0.45, "similarity_boost": 0.75}
    }).encode("utf-8")
    req = urllib.request.Request(url, data=payload, method="POST")
    req.add_header("xi-api-key", api_key)
    req.add_header("Content-Type", "application/json")
    req.add_header("Accept", "audio/mpeg")
    try:
        with urllib.request.urlopen(req, timeout=30) as resp:
            mp3_path = out_raw + ".mp3"
            with open(mp3_path, "wb") as f:
                f.write(resp.read())
            subprocess.run([FFMPEG, "-y", "-i", mp3_path, out_raw], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            os.remove(mp3_path)
            return True
    except Exception as e:
        print(f"  [ElevenLabs skipped/err]: {e}")
        return False


def try_gemini_tts(text, role, out_raw, api_key):
    if not GEMINI_API or not api_key:
        return False
    voice = "Charon" if role == "captain" else "Puck"
    prompt = f"Speak with gritty military survival tension ({role}): {text}"
    env = os.environ.copy()
    env["GEMINI_API_KEY"] = api_key
    try:
        r = subprocess.run(
            [GEMINI_API, "tts", prompt, "--voice", voice, "--out", out_raw],
            env=env, capture_output=True, text=True, timeout=45
        )
        if r.returncode == 0 and os.path.exists(out_raw) and os.path.getsize(out_raw) > 2000:
            return True
        print(f"  [Gemini TTS stderr]: {r.stderr.strip()[:120]}")
    except Exception as e:
        print(f"  [Gemini TTS err]: {e}")
    return False


def fallback_sapi(text, role, out_raw):
    rate = -1 if role == "captain" else 0
    ps_script = f'''
Add-Type -AssemblyName System.Speech
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
$synth.Rate = {rate}
$synth.Volume = 100
$synth.SetOutputToWaveFile("{out_raw}")
$synth.Speak("{text.replace('"', "'")}")
$synth.Dispose()
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps_script], check=True)
    return os.path.exists(out_raw) and os.path.getsize(out_raw) > 1000


def apply_radio_fx(in_wav, out_wav, role):
    if role == "captain":
        flt = "highpass=f=320,lowpass=f=3200,acompressor=threshold=0.12:ratio=4,aresample=44100,volume=1.35"
    else:
        flt = "highpass=f=110,lowpass=f=7500,acompressor=threshold=0.15:ratio=3,aresample=44100,volume=1.25"
    subprocess.run([FFMPEG, "-y", "-i", in_wav, "-af", flt, out_wav], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


def synthesize_sfx():
    sr = 44100
    siren_path = os.path.join(OUT_DIR, "09_morning_warning_siren.wav")
    dur = 3.0
    n = int(sr * dur)
    with wave.open(siren_path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        frames = bytearray()
        for i in range(n):
            t = i / sr
            env = min(1.0, t / 0.35) * min(1.0, max(0.0, (dur - t) / 0.6))
            freq = 220.0 + 95.0 * math.sin(2.0 * math.pi * 0.45 * t)
            sig = (0.55 * math.sin(2.0 * math.pi * freq * t) + 0.3 * math.sin(2.0 * math.pi * freq * 1.5 * t)) * env * 0.55
            frames += struct.pack("<h", int(max(-1.0, min(1.0, sig)) * 32767))
        wf.writeframes(frames)
    print("[SFX] Generated", siren_path)

    whoosh_path = os.path.join(OUT_DIR, "10_chain_burn_whoosh.wav")
    dur2 = 1.8
    n2 = int(sr * dur2)
    rng = random.Random(42)
    with wave.open(whoosh_path, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        frames = bytearray()
        lp = 0.0
        for i in range(n2):
            t = i / sr
            env = min(1.0, t / 0.08) * math.exp(-t * 1.6)
            white = rng.uniform(-1.0, 1.0)
            lp = lp * 0.88 + white * 0.12
            sig = (lp * 2.2 + 0.35 * math.sin(2.0 * math.pi * 65.0 * t)) * env * 0.65
            frames += struct.pack("<h", int(max(-1.0, min(1.0, sig)) * 32767))
        wf.writeframes(frames)
    print("[SFX] Generated", whoosh_path)


if __name__ == "__main__":
    g_key = load_gemini_key()
    print(f"Gemini CLI: {GEMINI_API}, Has Gemini Key: {bool(g_key)}, Has ElevenLabs Env: {bool(os.environ.get('ELEVENLABS_API_KEY'))}")
    for cid, role, text in DIALOGUES:
        raw = os.path.join(OUT_DIR, f"{cid}_raw.wav")
        final = os.path.join(OUT_DIR, f"{cid}.wav")
        used = "none"
        if try_elevenlabs(text, role, raw):
            used = "elevenlabs"
        elif try_gemini_tts(text, role, raw, g_key):
            used = "gemini_tts"
            time.sleep(2.5)
        elif fallback_sapi(text, role, raw):
            used = "sapi"
        if os.path.exists(raw):
            apply_radio_fx(raw, final, role)
            os.remove(raw)
            print(f"[DIALOGUE] {cid}.wav via {used} ({os.path.getsize(final)} bytes)")
        else:
            print(f"[ERROR] Failed to synthesize {cid}.wav")
    synthesize_sfx()
    print("=== ALL AUDIO GENERATED ===")

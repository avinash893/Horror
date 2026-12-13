import asyncio
import json
import math
import os
import random
import shutil
import struct
import subprocess
import time
import urllib.request
import wave

OUT_DIR = r"C:\Users\avina\Desktop\cGames\Horror\Assets\Audio\Dialogue"
os.makedirs(OUT_DIR, exist_ok=True)
FFMPEG = shutil.which("ffmpeg") or r"C:\Users\avina\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-8.1-full_build\bin\ffmpeg.EXE"

DIALOGUES = [
    ("01_captain_intro", "captain", "Go, son. Prove yourself. Survive these four days in the quarantine zone, and you'll be ready to walk into the real war."),
    ("02_captain_sector1_intel", "captain", "Listen up. There are no firearms left in Sector One — the infected overran the police houses. Check the Police Armory for melee gear, and head to The Rusty Club for alcohol. You'll need fire to break their blockade."),
    ("02b_captain_club_arrived", "captain", "Good, you made it into The Rusty Club. Grab alcohol bottles from the bar, find a rag and lighter, and press M to craft a Molotov."),
    ("03_recruit_chain", "recruit", "There must be something important inside of this zombie chain... I need to burn through them with a Molotov to get out."),
    ("03b_captain_chain_hint", "captain", "That's the quarantine choke point. Head back to The Rusty Club on the east road — grab alcohol, rags, and a lighter to burn them down."),
    ("04_recruit_chain_burned", "recruit", "The chain is burning. Now I just have to hold out until dawn to push past the border."),
    ("05_captain_day2", "captain", "Day two morning warning. Fast runners are swarming the valley — they move faster than you. Use hiding lockers to break sight, grab supplies, and burn down the infected Factory House."),
    ("06_captain_day3", "captain", "Day three warning. Volatile blast zombies are moving in — those things explode on contact. Keep your distance, grab firearms from the armory, and drop them before they get close."),
    ("07_captain_day4", "captain", "Final day, son. Every variant is converging — sprinters, bombers, heavy brutes. Survive this last wave and push north to the Extraction Dock."),
    ("07b_captain_factory_burned", "captain", "Factory House is up in flames. Good work, son. Push north and stay alive for extraction."),
    ("08a_captain_extract_now", "captain", "All four waves cleared. Move to the Northern Lake Pier now — the extraction boat is waiting."),
    ("08_captain_victory", "captain", "You did it, son. Four days in hell and you're still standing. Welcome to the real war."),
]


def run_ffmpeg(args):
    res = subprocess.run([FFMPEG, "-y"] + args, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"ffmpeg failed ({res.returncode}): {res.stderr.strip()}")


def synthesize_sfx():
    sr = 44100

    # 09: Morning warning siren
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

    # 10: Chain burn whoosh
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

    # 11: Walkie-Talkie PTT click-in (~0.13s: mechanical click transient + short band-limited VHF noise burst)
    click_in_raw = os.path.join(OUT_DIR, "_tmp_click_in_raw.wav")
    click_in_path = os.path.join(OUT_DIR, "11_radio_click_in.wav")
    dur_in = 0.13
    n_in = int(sr * dur_in)
    rng_in = random.Random(101)
    with wave.open(click_in_raw, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        frames = bytearray()
        for i in range(n_in):
            t = i / sr
            # Crisp mechanical switch impulse at 0-16ms + short VHF squelch burst
            click = (math.sin(2.0 * math.pi * 1850.0 * t) * 0.7 + math.sin(2.0 * math.pi * 620.0 * t) * 0.5) * math.exp(-t * 190.0)
            squelch_env = min(1.0, max(0.0, (t - 0.008) / 0.012)) * math.exp(-max(0.0, t - 0.025) * 28.0)
            squelch = rng_in.uniform(-1.0, 1.0) * squelch_env * 0.42
            sig = click * 0.75 + squelch
            frames += struct.pack("<h", int(max(-1.0, min(1.0, sig)) * 32767))
        wf.writeframes(frames)
    run_ffmpeg(["-i", click_in_raw, "-af", "highpass=f=350,lowpass=f=2850,aresample=44100", "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", click_in_path])
    os.remove(click_in_raw)
    print("[SFX] Generated", click_in_path)

    # 12: Walkie-Talkie PTT click-out (~0.17s: short band-limited VHF squelch tail + mechanical release transient)
    click_out_raw = os.path.join(OUT_DIR, "_tmp_click_out_raw.wav")
    click_out_path = os.path.join(OUT_DIR, "12_radio_click_out.wav")
    dur_out = 0.17
    n_out = int(sr * dur_out)
    rng_out = random.Random(202)
    with wave.open(click_out_raw, "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sr)
        frames = bytearray()
        for i in range(n_out):
            t = i / sr
            squelch_env = min(1.0, t / 0.015) * (1.0 if t < 0.09 else math.exp(-(t - 0.09) * 38.0))
            squelch = rng_out.uniform(-1.0, 1.0) * squelch_env * 0.44
            t_rel = max(0.0, t - 0.095)
            rel_active = 1.0 if t >= 0.095 else 0.0
            click = rel_active * (math.sin(2.0 * math.pi * 1550.0 * t_rel) * 0.65 + math.sin(2.0 * math.pi * 480.0 * t_rel) * 0.55) * math.exp(-t_rel * 170.0)
            sig = squelch + click * 0.80
            frames += struct.pack("<h", int(max(-1.0, min(1.0, sig)) * 32767))
        wf.writeframes(frames)
    run_ffmpeg(["-i", click_out_raw, "-af", "highpass=f=350,lowpass=f=2850,aresample=44100", "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", click_out_path])
    os.remove(click_out_raw)
    print("[SFX] Generated", click_out_path)


ELEVENLABS_UNAVAILABLE = False


def try_elevenlabs(text, role, out_raw):
    global ELEVENLABS_UNAVAILABLE
    if ELEVENLABS_UNAVAILABLE:
        return False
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
    backoffs = [10, 15]
    for attempt in range(len(backoffs) + 1):
        try:
            with urllib.request.urlopen(req, timeout=30) as resp:
                mp3_path = out_raw + ".mp3"
                with open(mp3_path, "wb") as f:
                    f.write(resp.read())
                run_ffmpeg(["-i", mp3_path, "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", out_raw])
                os.remove(mp3_path)
                return True
        except Exception as e:
            err_str = str(e)
            print(f"  [ElevenLabs attempt {attempt + 1} err]: {e}")
            if any(code in err_str for code in ("400", "401", "402", "403")):
                print("  [ElevenLabs] Non-retryable client/plan error; disabling ElevenLabs for remaining clips.")
                ELEVENLABS_UNAVAILABLE = True
                return False
            if attempt < len(backoffs):
                time.sleep(backoffs[attempt])
    return False


EDGE_TTS_UNAVAILABLE = False


def try_edge_tts(text, role, out_raw):
    global EDGE_TTS_UNAVAILABLE
    if EDGE_TTS_UNAVAILABLE:
        return False
    try:
        import edge_tts
    except Exception as e:
        print(f"  [edge-tts import err]: {e}")
        EDGE_TTS_UNAVAILABLE = True
        return False

    if role == "captain":
        voice = "en-US-ChristopherNeural"
        rate = "-6%"
        pitch = "-4Hz"
    else:
        voice = "en-US-AndrewNeural"
        rate = "+0%"
        pitch = "+0Hz"

    mp3_path = out_raw + ".mp3"

    async def _synth():
        comm = edge_tts.Communicate(text, voice=voice, rate=rate, pitch=pitch)
        await comm.save(mp3_path)

    backoffs = [10, 15]
    saw_403 = False
    for attempt in range(len(backoffs) + 1):
        try:
            asyncio.run(_synth())
            if os.path.exists(mp3_path) and os.path.getsize(mp3_path) > 500:
                run_ffmpeg(["-i", mp3_path, "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", out_raw])
                os.remove(mp3_path)
                return os.path.exists(out_raw) and os.path.getsize(out_raw) > 1000
        except Exception as e:
            err_str = str(e)
            if "403" in err_str:
                saw_403 = True
            print(f"  [edge-tts attempt {attempt + 1} err]: {e}")
            if os.path.exists(mp3_path):
                os.remove(mp3_path)
            if attempt < len(backoffs):
                print(f"  [edge-tts backoff] waiting {backoffs[attempt]}s...")
                time.sleep(backoffs[attempt])
    if saw_403:
        print("  [edge-tts] Persistent HTTP 403; disabling edge-tts for remaining clips and using SAPI fallback.")
        EDGE_TTS_UNAVAILABLE = True
    return False


def fallback_sapi(text, role, out_raw):
    rate = -1 if role == "captain" else 0
    ps_script = f'''
Add-Type -AssemblyName System.Speech
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {{ $synth.SelectVoice("Microsoft David Desktop") }} catch {{}}
$synth.Rate = {rate}
$synth.Volume = 100
$synth.SetOutputToWaveFile("{out_raw}")
$synth.Speak("{text.replace('"', "'")}")
$synth.Dispose()
'''
    subprocess.run(["powershell", "-NoProfile", "-Command", ps_script], check=True)
    return os.path.exists(out_raw) and os.path.getsize(out_raw) > 1000


def get_wav_duration(path):
    with wave.open(path, "r") as wf:
        return wf.getnframes() / float(wf.getframerate())


def apply_radio_fx(in_wav, out_wav, role):
    if role == "captain":
        click_in = os.path.join(OUT_DIR, "11_radio_click_in.wav")
        click_out = os.path.join(OUT_DIR, "12_radio_click_out.wav")
        speech_vhf = in_wav + ".vhf.wav"
        speech_mixed = in_wav + ".mix.wav"

        vhf_flt = (
            "highpass=f=380,lowpass=f=2850,"
            "equalizer=f=1500:t=q:w=1.4:g=5,"
            "acompressor=threshold=0.08:ratio=6:attack=5:release=60,"
            "acrusher=bits=11:mode=log:mix=0.15,"
            "aresample=44100"
        )
        run_ffmpeg(["-i", in_wav, "-af", vhf_flt, "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", speech_vhf])

        dur = max(0.2, get_wav_duration(speech_vhf))
        mix_cmd = [
            "-i", speech_vhf,
            "-f", "lavfi", "-i", f"anoisesrc=d={dur:.4f}:c=white:r=44100:a=1.0",
            "-filter_complex",
            "[1:a]highpass=f=350,lowpass=f=2800,volume=-28dB[bed];[0:a][bed]amix=inputs=2:duration=first:dropout_transition=0:normalize=0[out]",
            "-map", "[out]", "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le",
            speech_mixed,
        ]
        run_ffmpeg(mix_cmd)

        concat_cmd = [
            "-i", click_in,
            "-i", speech_mixed,
            "-i", click_out,
            "-filter_complex", "[0:a][1:a][2:a]concat=n=3:v=0:a=1[final]",
            "-map", "[final]", "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le",
            out_wav,
        ]
        run_ffmpeg(concat_cmd)

        for tmp in (speech_vhf, speech_mixed):
            if os.path.exists(tmp):
                os.remove(tmp)
    else:
        flt = "highpass=f=95,lowpass=f=8500,acompressor=threshold=0.14:ratio=2.5,aresample=44100,volume=1.20"
        run_ffmpeg(["-i", in_wav, "-af", flt, "-ac", "1", "-ar", "44100", "-c:a", "pcm_s16le", out_wav])


if __name__ == "__main__":
    print(f"Has ElevenLabs Env: {bool(os.environ.get('ELEVENLABS_API_KEY'))}, FFmpeg: {FFMPEG}")
    synthesize_sfx()

    for idx, (cid, role, text) in enumerate(DIALOGUES):
        raw = os.path.join(OUT_DIR, f"{cid}_raw.wav")
        final = os.path.join(OUT_DIR, f"{cid}.wav")
        used = "none"
        if try_elevenlabs(text, role, raw):
            used = "elevenlabs"
        elif try_edge_tts(text, role, raw):
            used = "edge_tts"
        elif fallback_sapi(text, role, raw):
            used = "sapi"

        if os.path.exists(raw):
            apply_radio_fx(raw, final, role)
            os.remove(raw)
            print(f"[DIALOGUE] {cid}.wav via {used} ({os.path.getsize(final)} bytes, {get_wav_duration(final):.2f}s)")
        else:
            print(f"[ERROR] Failed to synthesize {cid}.wav")

        if idx < len(DIALOGUES) - 1 and used in ("elevenlabs", "edge_tts"):
            time.sleep(2.5)

    print("=== ALL AUDIO GENERATED ===")

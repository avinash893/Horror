import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import generate_dialogues as gd

CP_DIALOGUES = [
    ("13_captain_cp1_reached", "captain", "Bridgehead shelter reached. Grab the supplies on the table, then head east toward the town and The Rusty Club."),
    ("14_captain_cp2_reached", "captain", "Checkpoint Two reached at Valley Outpost. Restock here, watch for fast runners, and burn down the infected Factory House."),
    ("15_captain_cp3_reached", "captain", "You made it to Checkpoint Three at Central Armory. Grab the heavy firepower on the rack and keep distance from blast infected."),
    ("16_captain_cp4_reached", "captain", "Final checkpoint reached at Extraction Pier. Grab what ammo you can and sprint onto the rescue boat at the dock."),
    ("17_captain_nudge_cp1", "captain", "Son, move across the bridge to Checkpoint One right in front of you. Get geared up before the wave closes in."),
    ("18_captain_nudge_cp2", "captain", "The sector border is open. Push north down the valley road to Checkpoint Two — there are supplies waiting."),
    ("19_captain_nudge_cp3", "captain", "Keep moving north past the ruins toward Central Armory. Checkpoint Three has the shotgun you need to survive."),
    ("20_captain_nudge_cp4", "captain", "Extraction Pier is northeast through the final gate! Get to Checkpoint Four and board that rescue boat!"),
]

if __name__ == "__main__":
    print(f"Synthesizing {len(CP_DIALOGUES)} Captain checkpoint guidance clips -> {gd.OUT_DIR}")
    for idx, (cid, role, text) in enumerate(CP_DIALOGUES):
        final = os.path.join(gd.OUT_DIR, f"{cid}.wav")
        raw = os.path.join(gd.OUT_DIR, f"{cid}_raw.wav")
        used = "none"
        if gd.try_elevenlabs(text, role, raw):
            used = "elevenlabs"
        elif gd.try_edge_tts(text, role, raw):
            used = "edge_tts"
        elif gd.fallback_sapi(text, role, raw):
            used = "sapi"

        if os.path.exists(raw):
            gd.apply_radio_fx(raw, final, role)
            os.remove(raw)
            print(f"[CP VOICE] {cid}.wav via {used} ({os.path.getsize(final)} bytes, {gd.get_wav_duration(final):.2f}s)")
        else:
            print(f"[ERROR] Failed to synthesize {cid}.wav")

        if idx < len(CP_DIALOGUES) - 1:
            time.sleep(10.5)

    print("=== CHECKPOINT VOICES DONE ===")

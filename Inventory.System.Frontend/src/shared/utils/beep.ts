let audio: AudioContext | undefined;

// A short beep, as a barcode reader makes. Without sound nothing else fails.
export async function beep() {
  try {
    audio ??= new AudioContext();
    // Browsers pause the audio until the user touches the page, and phones also when they lock
    if (audio.state !== "running") await audio.resume();
    const tone = audio.createOscillator();
    const volume = audio.createGain();
    const end = audio.currentTime + 0.12;
    tone.frequency.value = 1800;
    volume.gain.value = 0.3;
    // Fades out at the end: a sudden stop makes a click
    volume.gain.setValueAtTime(0.3, end - 0.02);
    volume.gain.linearRampToValueAtTime(0, end);
    tone.connect(volume).connect(audio.destination);
    tone.start();
    tone.stop(end);
  } catch {
    // The list on the screen also shows each scan
  }
}

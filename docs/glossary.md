# Glossary

Audio and machine-learning terms used in this project, in plain words.

## Loudness and levels

- **dBFS (decibels relative to full scale):** a level compared with the loudest value a digital audio file can hold.
  0 dBFS is that maximum, so levels are negative; every 6 dB is roughly half or double the signal size.
- **Peak:** the single loudest sample in a song, in dBFS. It tells the player how far a song can be turned up before
  it clips (distorts). Decoded MP3s can peak slightly above 0 dBFS.
- **LUFS (Loudness Units relative to Full Scale):** how loud audio *sounds* to a person, from the broadcast loudness
  standard (ITU-R BS.1770, EBU R128). Values are negative, and closer to 0 is louder. Typical songs: loud rock or EDM
  about -6 to -9 LUFS, acoustic or classical -14 to -20. Streaming services turn songs to about -14 LUFS so they
  sound equally loud.
- **LU (Loudness Unit):** a difference in LUFS. 1 LU = 1 dB.
- **K-weighting:** the filter the loudness standard applies first, so the measurement hears like an ear does: very low
  bass counts less, and the upper midrange slightly more.
- **Short-term loudness:** loudness over a 3 s window. The analysis takes one reading per second, so neighbouring
  readings overlap; this smooths the curve without losing timing.
- **Integrated loudness:** the loudness of a whole song. Silence and very quiet parts are left out (gating), so a long
  fade-out doesn't pull it down. Used to even out volume between songs.
- **Gating:** leaving out blocks that are silent (below -70 LUFS) or much quieter than the rest (10 LU below), when
  measuring a whole song.

## Sound character

- **Spectrum:** how much of the sound is at each frequency, from deep bass to high treble, at one moment.
- **Onset:** the start of a note or hit. Busyness is onsets per second. Clear notes (piano, drums) give many;
  a dense, sustained wall of sound (distorted guitars, pads) gives few.
- **Spectral centroid (brightness):** the "centre of gravity" of the spectrum, in Hz. High for cymbals, distortion
  and synth leads; low for bass-heavy or soft, muffled music.
- **Band share:** the share of the sound's power in a frequency range: bass below 150 Hz (kick drums, bass guitar),
  treble above 4 kHz (cymbals, hi-hats). Treble shares are small even in bright music, because most of the power
  in music sits lower down.

## Rhythm

- **Beat:** the regular pulse you would tap your foot to.
- **Downbeat:** the first beat of a bar, where crossfades and section changes sound most natural.
- **Bar:** a group of beats (usually four), from one downbeat to the next.
- **Tempo / BPM:** beats per minute. The analysis stores the median, so one missed beat doesn't skew it.

## Audio data

- **Sample rate:** how many times per second the sound is measured, e.g. 44,100 Hz for CD audio. Models often expect
  a set rate (CLAP 48,000 Hz), so audio is resampled.
- **Mono:** all channels averaged into one; most measures don't need stereo.
- **Window:** a stretch of a song that one measurement looks at (3 s for loudness, 10 s for CLAP).

## Machine learning

- **Embedding:** a list of numbers that describes something (here, 10 s of audio) so that similar things get similar
  numbers. The individual numbers mean nothing on their own; only distances between embeddings do.
- **CLAP (Contrastive Language-Audio Pretraining):** a model trained on sounds and their text descriptions. It turns
  10 s of audio into a 512-number embedding, and can do the same for text, so audio can be compared with words.
- **Similarity:** how close two embeddings are, from -1 (opposite) to 1 (identical), computed as their dot product
  because the embeddings have length 1.

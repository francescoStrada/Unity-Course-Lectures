---
title: Audio
nav_order: 8
---

# Audio

An introduction to the main concepts associated with audio in Unity is covered in [this](https://www.youtube.com/watch?v=BJss0gdGN3I) YouTube video (in Italian), part of the *Mixed Topics* [playlist](https://www.youtube.com/playlist?list=PLk0p6RIhmcfk310SRukee8fa4QNOqqPkX).

In this page you can find an overview of the [project contents](#project-material) and a [map of the lecture](#from-one-sound-to-a-whole-soundscape) that tells where each concept lives in the project.

> **Note:** the video was recorded before the project moved to **Unity 6.3**. The two scenes keep the names used in the video and work as they are. The `AudioManager` script still reads the keyboard with the legacy `Input` class, which keeps working because the project is set to use **both** input systems (*Project Settings > Player > Active Input Handling*). The Console shows a warning about the Input Manager being deprecated: it is expected.

## Project Material

All the videos refer to scenes and scripts contained in the "Assets/\_Audio" folder.

- [00_Audio](#00_audio)
- [01_Audio_Mixer](#01_audio_mixer)

<blockquote class="callout callout_default" theme="">
<p>Audio is easy to get wrong silently: wear headphones if you can, and make sure the <b>Game</b> view is not muted (the speaker button in its toolbar). Audio Sources are only heard through the <b>Audio Listener</b> of the scene, which sits on the camera of the player.</p> </blockquote>

### 00_Audio

![The scene seen from above: the range circle of the explosion source, the player start and the door](imgs/audio-00-explosion-range.png)

This scene shows the building blocks of **spatial audio**: an Audio Source that plays a clip from a position in the world, and the Audio Listener that hears it. Press Play, click inside the Game view and walk around with the first person controller (`InteractableFPSController`, the same prefab used in the Scripting scenes). The picture above is the scene seen from above (the labels are added by hand).

<blockquote class="callout callout_default" theme="">
<p>When you press Play, only the <b>door</b> makes a sound. The objects <code>Explosion</code> and <code>HER_Voice</code> are <b>disabled</b> in the Hierarchy: tick the checkbox at the top of their Inspector to switch them on, then press Play.</p> </blockquote>

The scene has three Audio Sources:

- **`Explosion_AudioSource`** (child of `Explosion`): plays the explosion clip (`156031__iwiploppenisse__explosion`) in a **loop**. It is a fully **3D** source (*Spatial Blend* set to 1) with a **Custom** volume rolloff and a **Max Distance** of about 29 units. Beyond that distance you hear nothing, and the player starts 35 units away from it (the dashed line in the picture): walk towards the green cube to enter its range and hear the volume follow the curve. Select the object and look at the Scene view: the gizmo draws the sphere of the Max Distance. Edit the rolloff curve while the scene is playing to hear the difference.
- **`HER_AudioSource`** (child of `HER_Voice`): plays a voice clip (`HER.mp3`) in a loop, with a Min Distance of 2 and a Max Distance of 10. The script `ObjectRotation` makes the object **orbit** around its parent `HER_Voice` at 20 degrees per second. Walk to the centre of the orbit with headphones on: because the source is spatialized, you hear the voice moving around your head.
- **The door's Audio Source**: has no clip assigned in the Inspector. The clip is chosen by a script, as described below.

![The Inspector of the explosion Audio Source](imgs/audio-00-audio-source-inspector.png)

The picture shows the settings of the explosion source. The *Spatial Blend* slider goes from **2D** (the sound ignores the position and is heard the same everywhere, like music or a menu click) to **3D** (volume and left/right balance depend on where the source is, relative to the listener). With a **Custom Rolloff** the *Min Distance* is not used (Unity writes "Controlled by curve"): the volume is read from the curve. With the other two rolloffs the sound is at full volume up to the Min Distance: with **Logarithmic** it then drops quickly, as sounds do in the real world, and stops getting quieter at the Max Distance (it does not necessarily become silent), while with **Linear** it fades evenly and is silent at the Max Distance. The first field takes the clip, and it is labelled *Audio Generator* in Unity 6.3.

For the details on the settings see the Unity manual pages about the [Audio Source](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AudioSource.html) and the [Audio Listener](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AudioListener.html).

<blockquote class="callout callout_default" theme="">
<p>A scene needs <b>exactly one</b> Audio Listener. Every new camera comes with one, so when you add a second camera (or a second player) Unity prints a warning at every frame: search for <code>t:AudioListener</code> in the Hierarchy to find the extra one and remove it.</p> </blockquote>

#### Triggering a sound from an event

The door of the scene is the `Door_Opener` prefab of the Scripting material, with the script `DoorAudio` (`Assets/_Audio/Scripts`) on top. To open it, walk into the doorway (the door has a trigger) or point at it and interact. The door raises the event `DoorRotating` every time it starts to rotate, passing `true` when it is opening and `false` when it is closing. `DoorAudio` subscribes to it and picks the clip:

```csharp
private void PlayDoorAudio(bool isOpening)
{
    if (_doorAudioSource != null)
    {
        AudioClip clipToPlay = isOpening ? _openingSound : _closingSound;
        _doorAudioSource.clip = clipToPlay;
        _doorAudioSource.Play();
    }
}
```

![The DoorAudio component with the two clip slots](imgs/audio-00-door-audio-inspector.png)

The two clips are fields of the script, assigned in the Inspector: in this scene *Opening Sound* is `364922__matrixxx__door-opening` (a very short clip, about 0.4 seconds) and *Closing Sound* is the explosion clip, so replace it with a better one when you try it. The script does not know anything about how the door opens: it only listens to its event. This is the pattern asked by assignment 4, where a responsive object reacts to the player with a sound.

A single Audio Source plays **one clip at a time**: `Play` on a source that is already playing restarts it, and changing the `clip` cuts the previous one. For short sounds that may overlap (footsteps, impacts, a clicking button) use [`PlayOneShot`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource.PlayOneShot.html) instead, which layers the new clip over what is already playing, or spread the sounds over several Audio Sources. See also [`AudioSource.Play`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource.Play.html).

### 01_Audio_Mixer

The same environment, now with an **Audio Mixer**, and with all the objects enabled: when you press Play you hear the soundtrack, the voice and the explosion together, and the door still reacts to the player. The soundtrack, the voice and the explosion are **2D** sources (the mixer is about the balance, not about the position), and only the door is 3D.

A mixer works like the tracks of a multitrack recorder: every Audio Source is sent to a **group** (a channel), and the volume, the effects and the mute of each group can be changed in one place. The mixer of the project is `SampleAudioMixer`, with this structure:

| Group | What goes into it |
| --- | --- |
| `Master` | The parent of all the others. |
| `Soundtrack` | The `Soundtrack` Audio Source, which plays the music (`Her_OST_Sleepwalker`). |
| `Voice` | The `HER_Voice` source. |
| `EnvironmentEffects` | The `Explosion` source and the door, the sounds that belong to the world. |

An Audio Source is connected to a group through its **Output** field. Open the mixer with **Window > Audio > Audio Mixer** and select `SampleAudioMixer` in the Project window.

![The Audio Mixer window with its snapshots and groups](imgs/audio-01-mixer-window.png)

On the left you can see the **Snapshots** (the star marks the one that is active when the scene starts) and the **Groups**. Every group is a strip with a fader that sets its volume in decibels, the buttons to mute (**M**), solo (**S**) or bypass the effects (**B**) of the group, and a list of effects (here only the *Attenuation* that every group has). While the scene is playing, the meters of the groups move. The *Exposed Parameters (0)* menu at the top right is empty: none of the mixer values is reachable from a script by name yet (a volume slider in the UI would need one).

For the details see the Unity manual pages about the [Audio Mixer](https://docs.unity3d.com/6000.3/Documentation/Manual/AudioMixer.html) and its [overview](https://docs.unity3d.com/6000.3/Documentation/Manual/AudioMixerOverview.html).

#### Snapshots

The mixer has three **snapshots**: `Soundtrack`, `Environment` and `Voice`. A snapshot is a saved copy of the settings of all the groups (their volumes and their effects), and the reason why they exist is that the balance between the sounds of an application changes with the moment: when a character speaks you want the music lower, in a calm moment you want the environment in the foreground.

![The faders of the groups in the three snapshots](imgs/audio-01-mixer-snapshots.png)

The picture shows the faders of the same four groups in each snapshot:

- **`Soundtrack`**: only the music is heard (0 dB), the voice and the environment are at -80 dB, which is silence.
- **`Voice`**: the voice is slightly boosted (+2 dB) and the music goes down to -33 dB, so that it stays as a background.
- **`Environment`**: only the environment sounds are heard (-5 dB), the music and the voice are silent.

The scene has an `AudioManager` object with the script of the same name, which holds a reference to the mixer and moves between the snapshots when you press **1**, **2** or **3**, with a transition of four seconds:

```csharp
private void Start()
{
    _soundtrackMixerSnapshot = _mainMixer.FindSnapshot("Soundtrack");
    _environmentMixerSnapshot = _mainMixer.FindSnapshot("Environment");
    _narrativeMixerSnapshot = _mainMixer.FindSnapshot("Voice");
}

private void Update()
{
    if (Input.GetKeyDown(KeyCode.Alpha1))
    {
        _soundtrackMixerSnapshot.TransitionTo(4f);
    }
    // ... same for the keys 2 and 3
}
```

[`FindSnapshot`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Audio.AudioMixer.FindSnapshot.html) looks a snapshot up **by name**, and [`TransitionTo`](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Audio.AudioMixerSnapshot.TransitionTo.html) blends the current settings into the ones of the snapshot over the given time in seconds, so the change is smooth instead of a cut. Press the keys while the scene plays and listen to how the groups cross-fade. Select a snapshot in the mixer window, change the faders and press the keys again to define your own balance.

## From one sound to a whole soundscape

The lecture goes from one sound to a whole environment. The table tells which scene shows each step, and what is **not** in the project and you should look at in the Unity documentation.

| Step | Concepts | Where |
| --- | --- | --- |
| How sound works in the engine | Audio Listener and Audio Source, 2D against 3D sounds, *Spatial Blend*, volume rolloff, Min and Max Distance | `00_Audio` (the explosion and the voice), `01_Audio_Mixer` (the 2D soundtrack) |
| Controlling an audio source | *Play On Awake*, *Loop*, `Play` from a script, triggering from an event | `00_Audio` (`DoorAudio`) |
| Managing the audio files | Import settings of an audio clip: compression format, load type, force to mono | The four clips of `Assets/_Audio/AudioAssets`: select one and look at its Inspector. See the manual page about [audio clips](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AudioClip.html) |
| Managing the whole mix | Groups, effects, snapshots and transitions | `01_Audio_Mixer` |
| Making it feel real | Reverb, the occlusion problem, spatializer plugins | Not in the project. See [Audio Reverb Zone](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AudioReverbZone.html) and the [Audio Spatializer SDK](https://docs.unity3d.com/6000.3/Documentation/Manual/AudioSpatializerSDK.html). Walls do **not** muffle the sound by default |
| Beyond Unity | Audio middleware such as FMOD and Wwise | Not in the project |

### The import settings of the clips

The four clips of the project use the default import settings: they are all **stereo**, with the **Decompress On Load** load type and the **Vorbis** compression format. With *Decompress On Load* the clip is stored in memory as uncompressed audio, which is cheap for the processor but not for memory. Counting 16 bits per sample, the 3 minute soundtrack (`Her_OST_Sleepwalker`, 197 seconds) takes about **38 MB**, the voice (`HER`, 74 seconds) about 13 MB and the explosion (8 seconds) about 1.4 MB. The door sound (0.4 seconds) takes less than 0.1 MB.

A long clip is the typical case where the default is not the best choice. Select `Her_OST_Sleepwalker` in the Project window and look at the import settings in the Inspector: with the **Streaming** load type the clip is read from the disk while it plays, and it takes very little memory. Short sounds that play often (the door, the explosion) are better kept in memory. You can compare the numbers in the **Profiler**, in the *Audio* module, after changing the load type and pressing *Apply*.

## Credits

<blockquote class="callout callout_default" theme="">
<p>The file names of the explosion (<code>156031__iwiploppenisse__explosion</code>) and of the door (<code>364922__matrixxx__door-opening</code>) follow the naming of <a href="https://freesound.org">Freesound</a>, where the authors are <b>iwiploppenisse</b> and <b>matrixxx</b>. The soundtrack (<code>Her_OST_Sleepwalker</code>) and the voice clip (<code>HER</code>) are named after the film <i>Her</i> and are third-party material, kept here for teaching purposes only. If you use sounds in your own project, take them from a source whose license allows it, and credit them in a file such as <code>AUDIO_CREDITS.txt</code>.</p> </blockquote>

# Video and audio

| File | What it decides |
|---|---|
| `Bitrate.cs` | how many bits video and audio get |
| `SizeEstimate.cs` | the size the ring promises in advance |
| `Containers.cs` | what can be moved over without re-encoding |
| `VideoEncoders.cs` | processor or video card |
| `FfmpegCommands.cs` | launch arguments, without the launch |
| `Ffmpeg.cs` | launch, progress, reason for an error |

## Levels

Bitrate = pixels × frames per second (up to 60) × the level's number, but at most 70% of the old one.

| Level | Bits per pixel | 1440p60 |
|---|---|---|
| Balanced | 0.08 | 17.7 Mbit/s |
| Small | 0.045 | 9.9 Mbit/s, same as the website |
| Smallest | 0.021 | 4.6 Mbit/s |

- Audio alone compresses to MP3: 192, 128 or 96 kbit/s, but at most 85, 70 or 50% of the old bitrate.
- Changing a bitrate: `SizeEstimate` takes it from here too, there must be no second formula.
- "Limit" always runs on the processor in two passes: a video card misses the size.

## Intentionally absent

- `ffprobe`: another 168 MB for five numbers, `Media/MediaInfoParser.cs` parses them.
- Size estimates for GIF and pictures: you can't know it before the job.

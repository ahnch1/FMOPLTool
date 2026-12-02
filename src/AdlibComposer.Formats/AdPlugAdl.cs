using System;
using System.Collections.Generic;
using System.IO;

namespace AdlibComposer.Formats;

// AdPlug adl.cpp — ScummVM Kyra AdLibDriver (LGPL 2.1로 AdPlug에 들어온 판) + CadlPlayer를 옮긴 것 (이 파일도 LGPL 2.1).
// 원본의 곡 자료 포인터는 _soundData 안 위치 (int, -1 = null)로 바꿨다. 효과음 프로그램은 재생 중 곡 자료를 고쳐 쓰므로 자료는 복사본.

/// <summary>
/// ADL (Westwood — Kyrandia 1 · 2 · Eye of the Beholder 1 · 2 · Lands of Lore). 판 1 (EoB1) · 3 (EoB2 · Kyra1) · 4 (Kyra2 · LoL).
/// 부곡이 여럿 (음악 + 효과음), AdPlug 기본 = 부곡 2. 72Hz. AdPlug adl.cpp.
/// </summary>
public sealed class AdlPlayer : OplPlayer
{
    private static readonly byte[] RegOffset = { 0x00, 0x01, 0x02, 0x08, 0x09, 0x0A, 0x10, 0x11, 0x12 };
    private static readonly ushort[] FreqTable = { 0x0134, 0x0147, 0x015A, 0x016F, 0x0184, 0x019C, 0x01B4, 0x01CE, 0x01E9, 0x0207, 0x0225, 0x0246 };
    // updateCallback46은 표 첫 값만 쓴다: _unkTable2 = { 1, 2, 1, 2, 3, 2 } → 첫 값 0x50 · 0x00 · 0x40
    private static readonly byte[] UnkTable2First = { 0x50, 0x00, 0x50, 0x00, 0x40, 0x00 };
    private static readonly byte[][] PitchBendTables =
    {
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x08, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x19, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x21 },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x06, 0x07, 0x09, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x22, 0x24 },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x06, 0x08, 0x09, 0x0A, 0x0C, 0x0D, 0x0E, 0x0F, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x19, 0x1A, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x22, 0x24, 0x25, 0x26 },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x06, 0x08, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16, 0x17, 0x18, 0x1A, 0x1C, 0x1D, 0x1E, 0x1F, 0x20, 0x21, 0x23, 0x25, 0x27, 0x28 },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x06, 0x08, 0x0A, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x11, 0x13, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1B, 0x1D, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x28, 0x2A },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x05, 0x07, 0x09, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x13, 0x15, 0x16, 0x17, 0x18, 0x19, 0x1B, 0x1D, 0x1F, 0x20, 0x21, 0x22, 0x23, 0x25, 0x27, 0x29, 0x2B, 0x2D },
        new byte[] { 0x00, 0x01, 0x02, 0x03, 0x05, 0x07, 0x09, 0x0B, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x13, 0x15, 0x16, 0x17, 0x18, 0x1A, 0x1C, 0x1E, 0x21, 0x24, 0x25, 0x26, 0x27, 0x29, 0x2B, 0x2D, 0x2F, 0x30 },
        new byte[] { 0x00, 0x01, 0x02, 0x04, 0x06, 0x08, 0x0A, 0x0C, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x13, 0x15, 0x18, 0x19, 0x1A, 0x1C, 0x1D, 0x1F, 0x21, 0x23, 0x25, 0x26, 0x27, 0x29, 0x2B, 0x2D, 0x2F, 0x30, 0x32 },
        new byte[] { 0x00, 0x01, 0x02, 0x04, 0x06, 0x08, 0x0A, 0x0D, 0x0E, 0x0F, 0x10, 0x11, 0x12, 0x14, 0x17, 0x1A, 0x19, 0x1A, 0x1C, 0x1E, 0x20, 0x22, 0x25, 0x28, 0x29, 0x2A, 0x2B, 0x2D, 0x2F, 0x31, 0x33, 0x35 },
        new byte[] { 0x00, 0x01, 0x03, 0x05, 0x07, 0x09, 0x0B, 0x0E, 0x0F, 0x10, 0x12, 0x14, 0x16, 0x18, 0x1A, 0x1B, 0x1C, 0x1D, 0x1E, 0x20, 0x22, 0x24, 0x26, 0x29, 0x2A, 0x2C, 0x2E, 0x30, 0x32, 0x34, 0x36, 0x39 },
        new byte[] { 0x00, 0x01, 0x03, 0x05, 0x07, 0x09, 0x0B, 0x0E, 0x0F, 0x10, 0x12, 0x14, 0x16, 0x19, 0x1B, 0x1E, 0x1F, 0x21, 0x23, 0x25, 0x27, 0x29, 0x2B, 0x2D, 0x2E, 0x2F, 0x31, 0x32, 0x34, 0x36, 0x39, 0x3C },
        new byte[] { 0x00, 0x01, 0x03, 0x05, 0x07, 0x0A, 0x0C, 0x0F, 0x10, 0x11, 0x13, 0x15, 0x17, 0x19, 0x1B, 0x1E, 0x1F, 0x20, 0x22, 0x24, 0x26, 0x28, 0x2B, 0x2E, 0x2F, 0x30, 0x32, 0x34, 0x36, 0x39, 0x3C, 0x3F },
        new byte[] { 0x00, 0x02, 0x04, 0x06, 0x08, 0x0B, 0x0D, 0x10, 0x11, 0x12, 0x14, 0x16, 0x18, 0x1B, 0x1E, 0x21, 0x22, 0x23, 0x25, 0x27, 0x29, 0x2C, 0x2F, 0x32, 0x33, 0x34, 0x36, 0x38, 0x3B, 0x34, 0x41, 0x44 },
        new byte[] { 0x00, 0x02, 0x04, 0x06, 0x08, 0x0B, 0x0D, 0x11, 0x12, 0x13, 0x15, 0x17, 0x1A, 0x1D, 0x20, 0x23, 0x24, 0x25, 0x27, 0x29, 0x2C, 0x2F, 0x32, 0x35, 0x36, 0x37, 0x39, 0x3B, 0x3E, 0x41, 0x44, 0x47 },
    };
    // 명령 표의 인수 바이트 수 (0x80 | 번호)
    private static readonly int[] OpValues =
    {
        1, 2, 1, 1, 2, 2, 0, 1, 0, 1, 2, 2, 1, 5, 1, 1,
        1, 3, 0, 1, 0, 4, 0, 0, 0, 0, 1, 0, 1, 1, 1, 0,
        1, 1, 0, 0, 1, 0, 1, 0, 0, 1, 0, 1, 2, 2, 1, 1,
        1, 0, 0, 1, 0, 2, 0, 0, 0, 1, 0, 0, 1, 1, 0, 2,
        0, 9, 1, 0, 2, 2, 2, 1, 1, 2, 0
    };

    private enum Effect { None, Slide, Vibrato, Secondary1 }

    private sealed class Channel
    {
        public bool lockFlag, repeating;
        public byte opExtraLevel2;
        public int dataptr = -1;
        public byte duration, repeatCounter;
        public sbyte baseOctave;
        public byte priority, dataptrStackPos;
        public readonly int[] dataptrStack = new int[4];
        public sbyte baseNote;
        public byte slideTempo, slideTimer;
        public short slideStep, vibratoStep;
        public byte vibratoStepRange, vibratoStepsCountdown, vibratoNumSteps, vibratoDelay, vibratoTempo, vibratoTimer, vibratoDelayCountdown,
            opExtraLevel1, spacing2, baseFreq, tempo, timer, regAx, regBx;
        public Effect primaryEffect, secondaryEffect;
        public byte fractionalSpacing, opLevel1, opLevel2, opExtraLevel3, twoChan, unk39, unk40, spacing1, durationRandomness,
            secondaryEffectTempo, secondaryEffectTimer;
        public sbyte secondaryEffectSize, secondaryEffectPos;
        public byte secondaryEffectRegbase;
        public ushort secondaryEffectData;
        public byte tempoReset, rawNote;
        public sbyte pitchBend;
        public byte volumeModifier;

        public void Clear()
        {
            lockFlag = repeating = false; opExtraLevel2 = 0; dataptr = -1; duration = repeatCounter = 0; baseOctave = 0; priority = dataptrStackPos = 0;
            Array.Clear(dataptrStack, 0, 4); baseNote = 0; slideTempo = slideTimer = 0; slideStep = vibratoStep = 0;
            vibratoStepRange = vibratoStepsCountdown = vibratoNumSteps = vibratoDelay = vibratoTempo = vibratoTimer = vibratoDelayCountdown = 0;
            opExtraLevel1 = spacing2 = baseFreq = tempo = timer = regAx = regBx = 0; primaryEffect = secondaryEffect = Effect.None;
            fractionalSpacing = opLevel1 = opLevel2 = opExtraLevel3 = twoChan = unk39 = unk40 = spacing1 = durationRandomness = 0;
            secondaryEffectTempo = secondaryEffectTimer = 0; secondaryEffectSize = secondaryEffectPos = 0; secondaryEffectRegbase = 0;
            secondaryEffectData = 0; tempoReset = rawNote = 0; pitchBend = 0; volumeModifier = 0;
        }
    }

    private struct QueueEntry { public int data; public byte id, volume; public static readonly QueueEntry Empty = new QueueEntry { data = -1 }; }

    // ---- 드라이버 상태
    private int curChannel;
    private byte soundTrigger;
    private ushort rnd = 0x1234;
    private byte beatDivider, beatDivCnt, callbackTimer = 0xFF, beatCounter, beatWaiting;
    private byte opLevelBD, opLevelHH, opLevelSD, opLevelTT, opLevelCY;
    private byte opExtraLevel1HH, opExtraLevel2HH, opExtraLevel1CY, opExtraLevel2CY, opExtraLevel2TT, opExtraLevel1TT, opExtraLevel1SD, opExtraLevel2SD, opExtraLevel1BD, opExtraLevel2BD;
    private byte[] soundData = new byte[0];
    private int soundDataSize;
    private readonly QueueEntry[] programQueue = new QueueEntry[16];
    private int programStartTimeout, programQueueStart, programQueueEnd;
    private bool retrySounds;
    private int sfxPointer = -1, sfxPriority, sfxVelocity;
    private readonly Channel[] channels = new Channel[10];
    private byte vibratoAndAMDepthBits, rhythmSectionBits, curRegOffset, tempo;
    private const ushort SyncJumpMask = 0;
    private const byte MusicVolume = 0xFF, SfxVolume = 0xFF;
    private int numPrograms, version;

    // ---- 재생기 상태
    private int numsubsongs, cursubsong;
    private readonly byte[] trackEntries = new byte[500];

    public static readonly string[] Extensions = { ".adl" };

    /// <summary>처음 고를 부곡 (AdPlug 기본 2).</summary>
    public int Subsong = 2;

    public AdlPlayer()
    {
        for (int i = 0; i < 10; i++) channels[i] = new Channel();
        for (int i = 0; i < 16; i++) programQueue[i] = QueueEntry.Empty;
    }

    public override string TypeName { get { return "Westwood ADL (version " + version + ")"; } }
    public override float Refresh { get { return 72.0f; } }
    public int Version { get { return version; } }
    public int Subsongs { get { return numsubsongs; } }

    // ------------------------------------------------------------ 읽기 (CadlPlayer)

    private static int Le16(byte[] b, int i) { return i + 1 < b.Length && i >= 0 ? b[i] | b[i + 1] << 8 : 0; }

    public override void Load(byte[] data)
    {
        int fileSize = data.Length;
        if (fileSize < 720) throw new InvalidDataException("ADL (Westwood) 파일이 너무 짧습니다.");
        Array.Copy(data, trackEntries, Math.Min(500, fileSize));
        int ofs = 500;
        version = 4;
        for (int i = 0; i < 500; i += 2)
        {
            int w = Le16(trackEntries, i);
            if (w >= 500 && w < 0xFFFF) { version = 3; ofs = 120; break; }
        }
        soundDataSize = fileSize - ofs;
        soundData = new byte[soundDataSize];
        Array.Copy(data, ofs, soundData, 0, soundDataSize);
        if (500 - ofs > 0) for (int i = ofs; i < 500; i++) trackEntries[i] = 0xFF;

        int numProgs;
        bool bad = false;
        if (version < 4)
        {
            numProgs = 150;
            for (int i = 0; i < numProgs * 2 && !bad; i += 2)
            {
                int w = Le16(soundData, i);
                if (w > 0 && w < 600) bad = true;
                else if (w > 0 && w < 1000) version = 1;
            }
            if (!bad && version > 1)
            {
                if (fileSize < 1120) bad = true;
                numProgs = 250;
                for (int i = 150 * 2; i < numProgs * 2 && !bad; i += 2)
                {
                    int w = Le16(soundData, i);
                    if (w > 0 && w < 1000) bad = true;
                }
            }
        }
        else
        {
            if (fileSize < 2500) bad = true;
            numProgs = 500;
            for (int i = 0; i < numProgs * 2 && !bad; i += 2)
            {
                int w = Le16(soundData, i);
                if (w > 0 && w < 2000) bad = true;
            }
        }
        if (bad) throw new InvalidDataException("ADL (Westwood) 자료가 아닙니다 (프로그램 표가 이상함).");

        numPrograms = version == 1 ? 150 : (version == 4 ? 500 : 250);
        programQueueStart = programQueueEnd = 0;
        programQueue[0] = QueueEntry.Empty;
        sfxPointer = -1;

        numsubsongs = 0;
        if (version == 4)
        {
            for (int i = 2 * 250; i > 0; i -= 2)
                if (Le16(trackEntries, i - 2) < numProgs) { numsubsongs = i / 2; break; }
        }
        else
        {
            for (int i = 120; i > 0; i--)
                if (trackEntries[i - 1] < numProgs) { numsubsongs = i; break; }
        }
        Rewind(Subsong);
    }

    /// <summary>소리가 걸린 부곡 번호들 (곡 표가 비지 않고 프로그램이 있는 것).</summary>
    public List<int> PlayableSubsongs()
    {
        var l = new List<int>();
        for (int t = 0; t < numsubsongs; t++)
        {
            int id = SoundId(t);
            if (id >= 0 && GetProgram(id) >= 0) l.Add(t);
        }
        return l;
    }

    private int SoundId(int track)
    {
        if (track < 0 || track >= numsubsongs) return -1;
        int id = version == 4 ? Le16(trackEntries, track << 1) : trackEntries[track];
        if ((id == 0xFFFF && version == 4) || (id == 0xFF && version < 4)) return -1;
        return id;
    }

    public override void Rewind(int subsong)
    {
        ResetAdLibState();
        StopAllChannels();
        Opl.Init();
        Opl.Write(1, 32);
        if (subsong >= numsubsongs) subsong = 0;
        if (subsong >= 0) cursubsong = subsong;
        int id = SoundId(cursubsong);
        if (id >= 0) StartSound(id, 0xFF);
    }

    public override bool Update()
    {
        Callback();
        for (int i = 0; i < 10; i++)
            if (channels[i].dataptr >= 0 && !channels[i].repeating) return true;
        return false;
    }

    // ------------------------------------------------------------ 드라이버 (AdLibDriver)

    private byte S(int i) { return i >= 0 && i < soundDataSize ? soundData[i] : (byte)0; }

    private static bool Advance(ref byte timer, byte t)
    {
        byte old = timer;
        timer = (byte)(timer + t);
        return timer < old;
    }

    private int CheckDataOffset(int ptr, long n)
    {
        if (ptr >= 0 && n >= -ptr && n <= (long)soundDataSize - ptr) return (int)(ptr + n);
        return -1;
    }

    private int GetProgram(int progId)
    {
        if (progId < 0 || progId >= soundDataSize / 2) return -1;
        int offset = Le16(soundData, 2 * progId);
        return offset == 0 || offset >= soundDataSize ? -1 : offset;
    }

    private int GetInstrument(int id) { return GetProgram(numPrograms + id); }

    private void WriteOPL(int reg, int val) { Opl.Write(reg & 0xff, val & 0xff); }

    private void StartSound(int track, int volume)
    {
        int trackData = GetProgram(track);
        if (trackData < 0) return;
        if (programQueueEnd == programQueueStart && programQueue[programQueueEnd].data >= 0) return;
        programQueue[programQueueEnd] = new QueueEntry { data = trackData, id = (byte)track, volume = (byte)volume };
        programQueueEnd = (programQueueEnd + 1) & 15;
    }

    private void StopAllChannels()
    {
        for (int channel = 0; channel <= 9; ++channel)
        {
            curChannel = channel;
            var chan = channels[channel];
            chan.priority = 0;
            chan.dataptr = -1;
            if (channel != 9) NoteOff(chan);
        }
        retrySounds = false;
        programQueueStart = programQueueEnd = 0;
        programQueue[0] = QueueEntry.Empty;
        programStartTimeout = 0;
    }

    private void Callback()
    {
        if (programStartTimeout != 0) --programStartTimeout;
        else SetupPrograms();
        ExecutePrograms();
        if (Advance(ref callbackTimer, tempo))
        {
            if (--beatDivCnt == 0)
            {
                beatDivCnt = beatDivider;
                ++beatCounter;
            }
        }
    }

    private void SetupPrograms()
    {
        int qi = programQueueStart;
        int ptr = programQueue[qi].data;
        if (programQueueStart == programQueueEnd && ptr < 0) return;

        var retrySound = QueueEntry.Empty;
        if (programQueue[qi].id == 0) retrySounds = true;
        else if (retrySounds) retrySound = programQueue[qi];
        byte volume = programQueue[qi].volume;

        programQueue[qi].data = -1;
        programQueueStart = (programQueueStart + 1) & 15;

        if (CheckDataOffset(ptr, 2) < 0) return;
        int chan = soundData[ptr];
        if (chan > 9 || (chan < 9 && CheckDataOffset(ptr, 4) < 0)) return;
        var channel = channels[chan];
        AdjustSfxData(ptr++, volume);
        int priority = soundData[ptr++];
        if (priority >= channel.priority)
        {
            InitChannel(channel);
            channel.priority = (byte)priority;
            channel.dataptr = ptr;
            channel.tempo = 0xFF;
            channel.timer = 0xFF;
            channel.duration = 1;
            channel.volumeModifier = chan <= 5 ? MusicVolume : SfxVolume;
            InitAdlibChannel(chan);
            programStartTimeout = 2;
            retrySound = QueueEntry.Empty;
        }
        if (retrySound.data >= 0) StartSound(retrySound.id, retrySound.volume);
    }

    private void AdjustSfxData(int ptr, int volume)
    {
        if (sfxPointer >= 0)
        {
            soundData[sfxPointer + 1] = (byte)sfxPriority;
            soundData[sfxPointer + 3] = (byte)sfxVelocity;
            sfxPointer = -1;
        }
        if (soundData[ptr] == 9) return;
        sfxPointer = ptr;
        sfxPriority = soundData[ptr + 1];
        sfxVelocity = soundData[ptr + 3];
        if (volume != 0xFF)
        {
            if (version >= 3)
            {
                int newVal = (((soundData[ptr + 3] + 63) * volume) >> 8) & 0xFF;
                soundData[ptr + 3] = (byte)(-newVal + 63);
                soundData[ptr + 1] = (byte)(((soundData[ptr + 1] * volume) >> 8) & 0xFF);
            }
            else
            {
                int newVal = ((sfxVelocity << 2) ^ 0xFF) * volume;
                soundData[ptr + 3] = (byte)((newVal >> 10) ^ 0x3F);
                soundData[ptr + 1] = (byte)(newVal >> 11);
            }
        }
    }

    private void ExecutePrograms()
    {
        for (curChannel = 9; curChannel >= 0; --curChannel)
        {
            var channel = channels[curChannel];
            if (channel.dataptr < 0) continue;
            if (channel.lockFlag && (SyncJumpMask & (1 << curChannel)) != 0) continue;
            curRegOffset = curChannel == 9 ? (byte)0 : RegOffset[curChannel];
            if (channel.tempoReset != 0) channel.tempo = tempo;

            int result = 1;
            if (Advance(ref channel.timer, channel.tempo))
            {
                if (--channel.duration != 0)
                {
                    if (channel.duration == channel.spacing2) NoteOff(channel);
                    if (channel.duration == channel.spacing1 && curChannel != 9) NoteOff(channel);
                }
                else result = 0;
            }

            while (result == 0 && channel.dataptr >= 0)
            {
                int opcode = 0xFF;
                if (CheckDataOffset(channel.dataptr, 1) >= 0) opcode = soundData[channel.dataptr++];
                if ((opcode & 0x80) != 0)
                {
                    opcode = Math.Min(opcode & 0x7F, OpValues.Length - 1);
                    int nvals = OpValues[opcode];
                    if (CheckDataOffset(channel.dataptr, nvals) < 0) { result = StopChannel(channel); break; }
                    int values = channel.dataptr;
                    channel.dataptr += nvals;
                    result = RunOpcode(opcode, channel, values);
                }
                else
                {
                    if (CheckDataOffset(channel.dataptr, 1) < 0) { result = StopChannel(channel); break; }
                    byte duration = soundData[channel.dataptr++];
                    SetupNote((byte)opcode, channel);
                    NoteOn(channel);
                    SetupDuration(duration, channel);
                    result = duration != 0 ? 1 : 0;
                }
            }

            if (result == 1)
            {
                RunEffect(channel.primaryEffect, channel);
                RunEffect(channel.secondaryEffect, channel);
            }
        }
    }

    private void RunEffect(Effect e, Channel c)
    {
        switch (e)
        {
            case Effect.Slide: PrimaryEffectSlide(c); break;
            case Effect.Vibrato: PrimaryEffectVibrato(c); break;
            case Effect.Secondary1: SecondaryEffect1(c); break;
        }
    }

    private void ResetAdLibState()
    {
        rnd = 0x1234;
        WriteOPL(0x01, 0x20);
        WriteOPL(0x08, 0x00);
        WriteOPL(0xBD, 0x00);
        InitChannel(channels[9]);
        for (int loop = 8; loop >= 0; loop--)
        {
            WriteOPL(0x40 + RegOffset[loop], 0x3F);
            WriteOPL(0x43 + RegOffset[loop], 0x3F);
            InitChannel(channels[loop]);
        }
    }

    private static void InitChannel(Channel channel)
    {
        byte backupEL2 = channel.opExtraLevel2;
        channel.Clear();
        channel.opExtraLevel2 = backupEL2;
        channel.tempo = 0xFF;
        channel.spacing1 = 1;
    }

    private void NoteOff(Channel channel)
    {
        if (curChannel >= 9) return;
        if (rhythmSectionBits != 0 && curChannel >= 6) return;
        channel.regBx &= 0xDF;
        WriteOPL(0xB0 + curChannel, channel.regBx);
    }

    private void InitAdlibChannel(int chan)
    {
        if (chan >= 9) return;
        if (rhythmSectionBits != 0 && chan >= 6) return;
        int offset = RegOffset[chan];
        WriteOPL(0x60 + offset, 0xFF);
        WriteOPL(0x63 + offset, 0xFF);
        WriteOPL(0x80 + offset, 0xFF);
        WriteOPL(0x83 + offset, 0xFF);
        WriteOPL(0xB0 + chan, 0x00);
        WriteOPL(0xB0 + chan, 0x20);
    }

    private ushort GetRandomNr()
    {
        rnd = (ushort)(rnd + 0x9248);
        ushort lowBits = (ushort)(rnd & 7);
        rnd >>= 3;
        rnd |= (ushort)(lowBits << 13);
        return rnd;
    }

    private void SetupDuration(byte duration, Channel channel)
    {
        if (channel.durationRandomness != 0)
        {
            channel.duration = (byte)(duration + (GetRandomNr() & channel.durationRandomness));
            return;
        }
        if (channel.fractionalSpacing != 0) channel.spacing2 = (byte)((duration >> 3) * channel.fractionalSpacing);
        channel.duration = duration;
    }

    private void SetupNote(byte rawNote, Channel channel, bool flag = false)
    {
        if (curChannel >= 9) return;
        channel.rawNote = rawNote;
        sbyte note = (sbyte)((rawNote & 0x0F) + channel.baseNote);
        sbyte octave = (sbyte)(((rawNote + channel.baseOctave) >> 4) & 0x0F);
        if (note >= 12)
        {
            octave = (sbyte)(octave + note / 12);
            note = (sbyte)(note % 12);
        }
        else if (note < 0)
        {
            sbyte octaves = (sbyte)(-(note + 1) / 12 + 1);
            octave = (sbyte)(octave - octaves);
            note = (sbyte)(note + 12 * octaves);
        }
        ushort freq = (ushort)(FreqTable[note] + channel.baseFreq);
        if (channel.pitchBend != 0 || flag)
        {
            int indexNote = Math.Min(rawNote & 0x0F, 11);
            if (channel.pitchBend >= 0) freq = (ushort)(freq + PitchBendTables[indexNote + 2][Math.Min((int)channel.pitchBend, 31)]);
            else freq = (ushort)(freq - PitchBendTables[indexNote][Math.Min(-channel.pitchBend, 31)]);
        }
        octave = (sbyte)(Math.Clamp((int)octave, 0, 7) << 2);
        channel.regAx = (byte)(freq & 0xFF);
        channel.regBx = (byte)((channel.regBx & 0x20) | (byte)octave | ((freq >> 8) & 0x03));
        WriteOPL(0xA0 + curChannel, channel.regAx);
        WriteOPL(0xB0 + curChannel, channel.regBx);
    }

    private void SetupInstrument(int regOffset, int dataptr, Channel channel)
    {
        if (curChannel >= 9) return;
        if (CheckDataOffset(dataptr, 11) < 0) return;
        WriteOPL(0x20 + regOffset, soundData[dataptr++]);
        WriteOPL(0x23 + regOffset, soundData[dataptr++]);
        byte temp = soundData[dataptr++];
        WriteOPL(0xC0 + curChannel, temp);
        channel.twoChan = (byte)(temp & 1);
        WriteOPL(0xE0 + regOffset, soundData[dataptr++]);
        WriteOPL(0xE3 + regOffset, soundData[dataptr++]);
        channel.opLevel1 = soundData[dataptr++];
        channel.opLevel2 = soundData[dataptr++];
        WriteOPL(0x40 + regOffset, CalculateOpLevel1(channel));
        WriteOPL(0x43 + regOffset, CalculateOpLevel2(channel));
        WriteOPL(0x60 + regOffset, soundData[dataptr++]);
        WriteOPL(0x63 + regOffset, soundData[dataptr++]);
        WriteOPL(0x80 + regOffset, soundData[dataptr++]);
        WriteOPL(0x83 + regOffset, soundData[dataptr++]);
    }

    private void NoteOn(Channel channel)
    {
        if (curChannel >= 9) return;
        channel.regBx |= 0x20;
        WriteOPL(0xB0 + curChannel, channel.regBx);
        int shift = 9 - Math.Clamp((int)(sbyte)channel.vibratoStepRange, 0, 9);
        ushort freq = (ushort)(((channel.regBx << 8) | channel.regAx) & 0x3FF);
        channel.vibratoStep = (short)((freq >> shift) & 0xFF);
        channel.vibratoDelayCountdown = channel.vibratoDelay;
    }

    private void AdjustVolume(Channel channel)
    {
        if (curChannel >= 9) return;
        WriteOPL(0x43 + RegOffset[curChannel], CalculateOpLevel2(channel));
        if (channel.twoChan != 0) WriteOPL(0x40 + RegOffset[curChannel], CalculateOpLevel1(channel));
    }

    private void PrimaryEffectSlide(Channel channel)
    {
        if (curChannel >= 9) return;
        if (!Advance(ref channel.slideTimer, channel.slideTempo)) return;
        short freq = (short)(((channel.regBx & 0x03) << 8) | channel.regAx);
        byte octave = (byte)(channel.regBx & 0x1C);
        byte noteOn = (byte)(channel.regBx & 0x20);
        freq = (short)(freq + Math.Clamp((int)channel.slideStep, -0x3FF, 0x3FF));
        if (channel.slideStep >= 0 && freq >= 734)
        {
            freq >>= 1;
            if ((freq & 0x3FF) == 0) ++freq;
            octave = (byte)(octave + 4);
        }
        else if (channel.slideStep < 0 && freq < 388)
        {
            if (freq < 0) freq = 0;
            freq = (short)(freq << 1);
            if ((freq & 0x3FF) == 0) --freq;
            octave = (byte)(octave - 4);
        }
        channel.regAx = (byte)(freq & 0xFF);
        channel.regBx = (byte)(noteOn | (octave & 0x1C) | ((freq >> 8) & 0x03));
        WriteOPL(0xA0 + curChannel, channel.regAx);
        WriteOPL(0xB0 + curChannel, channel.regBx);
    }

    private void PrimaryEffectVibrato(Channel channel)
    {
        if (curChannel >= 9) return;
        if (channel.vibratoDelayCountdown != 0) { --channel.vibratoDelayCountdown; return; }
        if (Advance(ref channel.vibratoTimer, channel.vibratoTempo))
        {
            if (--channel.vibratoStepsCountdown == 0)
            {
                channel.vibratoStep = (short)-channel.vibratoStep;
                channel.vibratoStepsCountdown = channel.vibratoNumSteps;
            }
            ushort freq = (ushort)(((channel.regBx << 8) | channel.regAx) & 0x3FF);
            freq = (ushort)(freq + channel.vibratoStep);
            channel.regAx = (byte)(freq & 0xFF);
            channel.regBx = (byte)((channel.regBx & 0xFC) | (freq >> 8));
            WriteOPL(0xA0 + curChannel, channel.regAx);
            WriteOPL(0xB0 + curChannel, channel.regBx);
        }
    }

    private void SecondaryEffect1(Channel channel)
    {
        if (curChannel >= 9) return;
        if (Advance(ref channel.secondaryEffectTimer, channel.secondaryEffectTempo))
        {
            if (--channel.secondaryEffectPos < 0) channel.secondaryEffectPos = channel.secondaryEffectSize;
            WriteOPL(channel.secondaryEffectRegbase + curRegOffset, S(channel.secondaryEffectData + channel.secondaryEffectPos));
        }
    }

    private static byte CalculateOpLevel1(Channel channel)
    {
        byte value = (byte)(channel.opLevel1 & 0x3F);
        if (channel.twoChan != 0)
        {
            value = (byte)(value + channel.opExtraLevel1);
            value = (byte)(value + channel.opExtraLevel2);
            ushort level3 = (ushort)((channel.opExtraLevel3 ^ 0x3F) * channel.volumeModifier);
            if (level3 != 0) { level3 = (ushort)(level3 + 0x3F); level3 >>= 8; }
            value = (byte)(value + (level3 ^ 0x3F));
        }
        value = Math.Min(value, (byte)0x3F);
        if (channel.volumeModifier == 0) value = 0x3F;
        return (byte)(value | (channel.opLevel1 & 0xC0));
    }

    private static byte CalculateOpLevel2(Channel channel)
    {
        byte value = (byte)(channel.opLevel2 & 0x3F);
        value = (byte)(value + channel.opExtraLevel1);
        value = (byte)(value + channel.opExtraLevel2);
        ushort level3 = (ushort)((channel.opExtraLevel3 ^ 0x3F) * channel.volumeModifier);
        if (level3 != 0) { level3 = (ushort)(level3 + 0x3F); level3 >>= 8; }
        value = (byte)(value + (level3 ^ 0x3F));
        value = Math.Min(value, (byte)0x3F);
        if (channel.volumeModifier == 0) value = 0x3F;
        return (byte)(value | (channel.opLevel2 & 0xC0));
    }

    private static byte CheckValue(int val) { return (byte)Math.Clamp((int)(short)val, 0, 0x3F); }

    // ------------------------------------------------------------ 명령

    private int RunOpcode(int op, Channel ch, int v)
    {
        byte V(int i) { return soundData[v + i]; }
        short Le(int i) { return (short)(V(i) | V(i + 1) << 8); }
        switch (op)
        {
            case 0: ch.repeatCounter = V(0); return 0;
            case 1:
                if (--ch.repeatCounter != 0)
                {
                    short add = Le(0);
                    if (CheckDataOffset(ch.dataptr, add) >= 0) ch.dataptr += add;
                }
                return 0;
            case 2: return SetupProgramOp(ch, V(0));
            case 3: ch.spacing1 = V(0); return 0;
            case 4:
                {
                    short add = Le(0);
                    ch.dataptr = version == 1 ? CheckDataOffset(0, add - 191) : CheckDataOffset(ch.dataptr, add);
                    if (ch.dataptr < 0) return StopChannel(ch);
                    if (add < 0) ch.repeating = true;
                    return 0;
                }
            case 5:
                {
                    short add = Le(0);
                    if (ch.dataptrStackPos >= 4) return 0;
                    ch.dataptrStack[ch.dataptrStackPos++] = ch.dataptr;
                    ch.dataptr = version < 3 ? CheckDataOffset(0, add - 191) : CheckDataOffset(ch.dataptr, add);
                    if (ch.dataptr < 0) ch.dataptr = ch.dataptrStack[--ch.dataptrStackPos];
                    return 0;
                }
            case 6:
                if (ch.dataptrStackPos == 0) return StopChannel(ch);
                ch.dataptr = ch.dataptrStack[--ch.dataptrStackPos];
                return 0;
            case 7: ch.baseOctave = (sbyte)V(0); return 0;
            case 9:
                SetupDuration(V(0), ch);
                NoteOff(ch);
                return V(0) != 0 ? 1 : 0;
            case 10: WriteOPL(V(0), V(1)); return 0;
            case 11:
                SetupNote(V(0), ch);
                SetupDuration(V(1), ch);
                return V(1) != 0 ? 1 : 0;
            case 12: ch.baseNote = (sbyte)V(0); return 0;
            case 13:
                {
                    ch.secondaryEffectTimer = ch.secondaryEffectTempo = V(0);
                    ch.secondaryEffectSize = ch.secondaryEffectPos = (sbyte)V(1);
                    ch.secondaryEffectRegbase = V(2);
                    ch.secondaryEffectData = (ushort)(((V(3) | V(4) << 8)) - 191);
                    ch.secondaryEffect = Effect.Secondary1;
                    int start = ch.secondaryEffectData + ch.secondaryEffectSize;
                    if (start < 0 || start >= soundDataSize) ch.secondaryEffect = Effect.None;
                    return 0;
                }
            case 14:
                {
                    if (V(0) > 9) return 0;
                    int backup = ch.dataptr;
                    var c2 = channels[V(0)];
                    c2.duration = 0; c2.priority = 0; c2.dataptr = -1;
                    ch.dataptr = backup;
                    return 0;
                }
            case 15:
                {
                    int ptr = GetProgram(V(0));
                    if (ptr < 0) return 0;
                    int chan = soundData[ptr];
                    if (chan > 9 || channels[chan].dataptr < 0) return 0;
                    if (channels[chan].repeating) ch.repeating = true;
                    ch.dataptr -= 2;
                    return 2;
                }
            case 16:
                {
                    int instrument = GetInstrument(V(0));
                    if (instrument < 0) return 0;
                    SetupInstrument(curRegOffset, instrument, ch);
                    return 0;
                }
            case 17:
                ch.slideTempo = V(0);
                ch.slideStep = (short)(V(1) << 8 | V(2));
                ch.primaryEffect = Effect.Slide;
                ch.slideTimer = 0xFF;
                return 0;
            case 18: ch.primaryEffect = Effect.None; ch.slideStep = 0; return 0;
            case 19: ch.baseFreq = V(0); return 0;
            case 21:
                ch.vibratoTempo = V(0);
                ch.vibratoStepRange = V(1);
                ch.vibratoStepsCountdown = (byte)(V(2) + 1);
                ch.vibratoNumSteps = (byte)(V(2) << 1);
                ch.vibratoDelay = V(3);
                ch.primaryEffect = Effect.Vibrato;
                return 0;
            case 26: ch.priority = V(0); return 0;
            case 28:
                beatDivider = beatDivCnt = (byte)(V(0) >> 1);
                callbackTimer = 0xFF;
                beatCounter = beatWaiting = 0;
                return 0;
            case 29:
                if ((beatCounter & V(0)) != 0 && beatWaiting != 0) { beatWaiting = 0; return 0; }
                if ((beatCounter & V(0)) == 0) ++beatWaiting;
                ch.dataptr -= 2;
                ch.duration = 1;
                return 2;
            case 30: ch.opExtraLevel1 = V(0); AdjustVolume(ch); return 0;
            case 32: SetupDuration(V(0), ch); return V(0) != 0 ? 1 : 0;
            case 33: SetupDuration(V(0), ch); NoteOn(ch); return V(0) != 0 ? 1 : 0;
            case 36: ch.fractionalSpacing = (byte)(V(0) & 7); return 0;
            case 38: tempo = V(0); return 0;
            case 39: ch.secondaryEffect = Effect.None; return 0;
            case 41: ch.tempo = V(0); return 0;
            case 43: ch.opExtraLevel3 = V(0); return 0;
            case 44:
            case 45:
                {
                    if (V(0) > 9) return 0;
                    int backup = curChannel;
                    curChannel = V(0);
                    var c2 = channels[curChannel];
                    if (op == 44) c2.opExtraLevel2 = V(1); else c2.opExtraLevel2 = (byte)(c2.opExtraLevel2 + V(1));
                    AdjustVolume(c2);
                    curChannel = backup;
                    return 0;
                }
            case 46:
                if ((V(0) & 1) != 0) vibratoAndAMDepthBits |= 0x80; else vibratoAndAMDepthBits &= 0x7F;
                WriteOPL(0xBD, vibratoAndAMDepthBits);
                return 0;
            case 47:
                if ((V(0) & 1) != 0) vibratoAndAMDepthBits |= 0x40; else vibratoAndAMDepthBits &= 0xBF;
                WriteOPL(0xBD, vibratoAndAMDepthBits);
                return 0;
            case 48: ch.opExtraLevel1 = (byte)(ch.opExtraLevel1 + V(0)); AdjustVolume(ch); return 0;
            case 51:
                {
                    if (V(0) > 9) return 0;
                    int backup = curChannel;
                    curChannel = V(0);
                    int dbackup = ch.dataptr;
                    var c2 = channels[curChannel];
                    c2.duration = c2.priority = 0;
                    c2.dataptr = -1;
                    c2.opExtraLevel2 = 0;
                    if (curChannel != 9)
                    {
                        int regOff = RegOffset[curChannel];
                        WriteOPL(0xC0 + curChannel, 0x00);
                        WriteOPL(0x43 + regOff, 0x3F);
                        WriteOPL(0x83 + regOff, 0xFF);
                        WriteOPL(0xB0 + curChannel, 0x00);
                    }
                    curChannel = backup;
                    ch.dataptr = dbackup;
                    return 0;
                }
            case 53:
                {
                    if (curChannel >= 9) return 0;
                    ushort mask = (ushort)(V(0) << 8 | V(1));
                    ushort note = (ushort)(((ch.regBx & 0x1F) << 8) | ch.regAx);
                    note = (ushort)(note + (mask & GetRandomNr()));
                    note |= (ushort)((ch.regBx & 0x20) << 8);
                    WriteOPL(0xA0 + curChannel, note & 0xFF);
                    WriteOPL(0xB0 + curChannel, (note & 0xFF00) >> 8);
                    return 0;
                }
            case 54: ch.primaryEffect = Effect.None; return 0;
            case 57:
                ch.pitchBend = (sbyte)V(0);
                SetupNote(ch.rawNote, ch, true);
                return 0;
            case 58: ch.tempo = tempo; return 0;
            case 59: case 64: return 0;
            case 60: ch.durationRandomness = V(0); return 0;
            case 61: ch.tempo = (byte)Math.Clamp(ch.tempo + (sbyte)V(0), 1, 255); return 0;
            case 63:
                {
                    int entry = V(1);
                    if (entry + 2 > 6) return 0;
                    if (V(0) == 2) WriteOPL(0xA0, UnkTable2First[entry + 1]);
                    return 0;
                }
            case 65: return SetupRhythmSection(ch, v);
            case 66:
                WriteOPL(0xBD, (rhythmSectionBits & ~(V(0) & 0x1F)) | 0x20);
                rhythmSectionBits |= V(0);
                WriteOPL(0xBD, vibratoAndAMDepthBits | 0x20 | rhythmSectionBits);
                return 0;
            case 67:
                rhythmSectionBits = 0;
                WriteOPL(0xBD, vibratoAndAMDepthBits);
                return 0;
            case 68: RhythmLevel(V(0), V(1), 2); return 0;
            case 69: RhythmLevel(V(0), V(1), 0); return 0;
            case 70: RhythmLevel(V(0), V(1), 1); return 0;
            case 71: soundTrigger = V(0); return 0;
            case 72: ch.tempoReset = V(0); return 0;
            case 73: ch.unk39 = V(0); ch.unk40 = V(1); return 0;
            default: return StopChannel(ch);   // 8 · 20 · 22~25 · 27 · 31 · 34 · 35 · 37 · 40 · 42 · 49 · 50 · 52 · 55 · 56 · 62 · 74
        }
    }

    private int StopChannel(Channel ch)
    {
        ch.priority = 0;
        if (curChannel != 9) NoteOff(ch);
        ch.dataptr = -1;
        return 2;
    }

    private int SetupProgramOp(Channel ch, byte prog)
    {
        if (prog == 0xFF) return 0;
        int ptr = GetProgram(prog);
        if (CheckDataOffset(ptr, 2) < 0) return 0;
        int chan = soundData[ptr++];
        int priority = soundData[ptr++];
        if (chan > 9) return 0;
        var c2 = channels[chan];
        if (priority >= c2.priority)
        {
            int backup = ch.dataptr;
            programStartTimeout = 2;
            InitChannel(c2);
            c2.priority = (byte)priority;
            c2.dataptr = ptr;
            c2.tempo = 0xFF;
            c2.timer = 0xFF;
            c2.duration = 1;
            c2.volumeModifier = chan <= 5 ? MusicVolume : SfxVolume;
            InitAdlibChannel(chan);
            ch.dataptr = backup;
        }
        return 0;
    }

    private int SetupRhythmSection(Channel ch, int v)
    {
        int channelBackUp = curChannel;
        byte regOffsetBackUp = curRegOffset;

        curChannel = 6; curRegOffset = RegOffset[6];
        int instrument = GetInstrument(soundData[v]);
        if (instrument >= 0) SetupInstrument(curRegOffset, instrument, ch);
        opLevelBD = ch.opLevel2;

        curChannel = 7; curRegOffset = RegOffset[7];
        instrument = GetInstrument(soundData[v + 1]);
        if (instrument >= 0) SetupInstrument(curRegOffset, instrument, ch);
        opLevelHH = ch.opLevel1;
        opLevelSD = ch.opLevel2;

        curChannel = 8; curRegOffset = RegOffset[8];
        instrument = GetInstrument(soundData[v + 2]);
        if (instrument >= 0) SetupInstrument(curRegOffset, instrument, ch);
        opLevelTT = ch.opLevel1;
        opLevelCY = ch.opLevel2;

        channels[6].regBx = (byte)(soundData[v + 3] & 0x2F);
        WriteOPL(0xB6, channels[6].regBx);
        WriteOPL(0xA6, soundData[v + 4]);
        channels[7].regBx = (byte)(soundData[v + 5] & 0x2F);
        WriteOPL(0xB7, channels[7].regBx);
        WriteOPL(0xA7, soundData[v + 6]);
        channels[8].regBx = (byte)(soundData[v + 7] & 0x2F);
        WriteOPL(0xB8, channels[8].regBx);
        WriteOPL(0xA8, soundData[v + 8]);

        rhythmSectionBits = 0x20;
        curRegOffset = regOffsetBackUp;
        curChannel = channelBackUp;
        return 0;
    }

    /// <summary>mode 2 = setRhythmLevel2, 0 = changeRhythmLevel1, 1 = setRhythmLevel1.</summary>
    private void RhythmLevel(byte ops, byte v, int mode)
    {
        // 순서: HH (51h) · CY (55h) · TT (52h) · SD (54h) · BD (53h)
        if ((ops & 1) != 0) Level(ref opExtraLevel1HH, ref opExtraLevel2HH, opLevelHH, v, mode, 0x51);
        if ((ops & 2) != 0) Level(ref opExtraLevel1CY, ref opExtraLevel2CY, opLevelCY, v, mode, 0x55);
        if ((ops & 4) != 0) Level(ref opExtraLevel1TT, ref opExtraLevel2TT, opLevelTT, v, mode, 0x52);
        if ((ops & 8) != 0) Level(ref opExtraLevel1SD, ref opExtraLevel2SD, opLevelSD, v, mode, 0x54);
        if ((ops & 16) != 0) Level(ref opExtraLevel1BD, ref opExtraLevel2BD, opLevelBD, v, mode, 0x53);
    }

    private void Level(ref byte extra1, ref byte extra2, byte level, byte v, int mode, int reg)
    {
        switch (mode)
        {
            case 2:
                extra2 = v;
                WriteOPL(reg, CheckValue(v + level + extra1 + extra2));
                break;
            case 0:
                extra1 = CheckValue(v + level + extra1 + extra2);
                WriteOPL(reg, extra1);
                break;
            default:
                extra1 = v;
                WriteOPL(reg, CheckValue(v + level + extra2));
                break;
        }
    }

    // ------------------------------------------------------------ Jukebox

    /// <summary>"파일::n" = 소리가 걸린 부곡 중 n번째 (없으면 AdPlug 기본 부곡 2).</summary>
    public static VgmSong Load(string path)
    {
        int idx = -1;
        int sep = path.LastIndexOf("::", StringComparison.Ordinal);
        if (sep > 1 && int.TryParse(path.Substring(sep + 2), out int n)) { idx = n; path = path.Substring(0, sep); }
        var data = File.ReadAllBytes(path);
        var probe = new AdlPlayer();
        probe.Attach(new NullOut());
        probe.Load(data);
        var list = probe.PlayableSubsongs();
        int sub = idx >= 0 && idx < list.Count ? list[idx] : 2;
        var p = new AdlPlayer { Subsong = sub };
        var v = AdPlugHost.Render(p, data, Path.GetFileNameWithoutExtension(path) + (list.Count > 1 ? " #" + sub : ""), "ADL", "PC (Westwood ADL)");
        v.FilePath = path;
        v.SourceFormat = "ADL (Westwood v" + p.Version + ", 부곡 " + sub + ")" + v.SourceFormat.Substring(3);
        return v;
    }

    public static List<string> Tracks(string path)
    {
        var l = new List<string>();
        string name = Path.GetFileNameWithoutExtension(path);
        try
        {
            var p = new AdlPlayer();
            p.Attach(new NullOut());
            p.Load(File.ReadAllBytes(path));
            foreach (int t in p.PlayableSubsongs()) l.Add(name + " #" + t);
        }
        catch (Exception) { }
        if (l.Count == 0) l.Add(name);
        return l;
    }

    private sealed class NullOut : IOplOut
    {
        public int Chip { get; private set; }
        public void Write(int reg, int val) { }
        public void SetChip(int n) { Chip = n; }
        public void Init() { }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// Writes a Motion-JPEG AVI file, frame by frame (the time-lapse film). Each frame is a JPEG; the file plays in
/// Windows' Films and TV app, VLC and every video editor. No external encoder is needed. The headers are written with
/// placeholder sizes and patched when the file is closed.
/// </summary>
public class AviWriter
{
    readonly FileStream fs;
    readonly BinaryWriter w;
    readonly int width, height, fps;
    readonly List<int> offsets = new List<int>(), sizes = new List<int>();
    long riffSizePos, totalFramesPos, lengthPos, moviSizePos, moviStart;
    int maxFrame;
    public int Frames { get { return sizes.Count; } }
    public int Width { get { return width; } }
    public int Height { get { return height; } }
    public string Path { get; private set; }

    public AviWriter(string path, int width, int height, int fps)
    {
        Path = path; this.width = width; this.height = height; this.fps = fps;
        fs = new FileStream(path, FileMode.Create, FileAccess.ReadWrite);
        w = new BinaryWriter(fs);
        Four("RIFF"); riffSizePos = fs.Position; w.Write(0); Four("AVI ");
        // header list
        Four("LIST"); long hdrlSizePos = fs.Position; w.Write(0); long hdrlStart = fs.Position; Four("hdrl");
        Four("avih"); w.Write(56);
        w.Write(1000000 / fps);          // microseconds per frame
        w.Write(0);                      // max bytes per second
        w.Write(0);                      // padding granularity
        w.Write(0x10);                   // AVIF_HASINDEX
        totalFramesPos = fs.Position; w.Write(0);
        w.Write(0);                      // initial frames
        w.Write(1);                      // streams
        w.Write(0);                      // suggested buffer size
        w.Write(width); w.Write(height);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        // stream list
        Four("LIST"); long strlSizePos = fs.Position; w.Write(0); long strlStart = fs.Position; Four("strl");
        Four("strh"); w.Write(56);
        Four("vids"); Four("MJPG");
        w.Write(0);                      // flags
        w.Write((short)0); w.Write((short)0);   // priority, language
        w.Write(0);                      // initial frames
        w.Write(1); w.Write(fps);        // scale, rate
        w.Write(0);                      // start
        lengthPos = fs.Position; w.Write(0);
        w.Write(0);                      // suggested buffer size
        w.Write(-1);                     // quality
        w.Write(0);                      // sample size
        w.Write((short)0); w.Write((short)0); w.Write((short)width); w.Write((short)height);
        Four("strf"); w.Write(40);
        w.Write(40); w.Write(width); w.Write(height); w.Write((short)1); w.Write((short)24);
        Four("MJPG"); w.Write(width * height * 3); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        Patch(strlSizePos, (int)(fs.Position - strlStart));
        Patch(hdrlSizePos, (int)(fs.Position - hdrlStart));
        // the frames
        Four("LIST"); moviSizePos = fs.Position; w.Write(0); moviStart = fs.Position; Four("movi");
    }

    void Four(string s) { w.Write(Encoding.ASCII.GetBytes(s)); }
    void Patch(long at, int value) { long here = fs.Position; fs.Position = at; w.Write(value); fs.Position = here; }

    public void AddFrame(byte[] jpeg)
    {
        offsets.Add((int)(fs.Position - moviStart));
        sizes.Add(jpeg.Length);
        if (jpeg.Length > maxFrame) maxFrame = jpeg.Length;
        Four("00dc"); w.Write(jpeg.Length); w.Write(jpeg);
        if ((jpeg.Length & 1) == 1) w.Write((byte)0);
    }

    public void Close()
    {
        Patch(moviSizePos, (int)(fs.Position - moviStart));
        Four("idx1"); w.Write(sizes.Count * 16);
        for (int i = 0; i < sizes.Count; i++) { Four("00dc"); w.Write(0x10); w.Write(offsets[i]); w.Write(sizes[i]); }
        Patch(riffSizePos, (int)(fs.Position - 8));
        Patch(totalFramesPos, sizes.Count);
        Patch(lengthPos, sizes.Count);
        w.Flush(); w.Close();
    }
}

using System.IO;
using UnityEngine;

internal static class PlaytestCapture
{
    internal static void Frame(string file, int w = 1280, int h = 720)
    {
        if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var cam = Camera.main;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var rt = RenderTexture.GetTemporary(w, h, 24);
        var old = RenderTexture.active;
        var target = cam.targetTexture;
        try
        {
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            // A changed target rebuilds the font atlas at the new canvas scale on the next render.
            cam.Render();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Logs/" + file + ".png", tex.EncodeToPNG());
            Debug.Log("Captured " + file);
        }
        finally
        {
            cam.targetTexture = target;
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(tex);
        }
    }
}

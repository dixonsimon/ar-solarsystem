using UnityEngine;

/// Editor-only helper: renders the current game view (camera + overlay canvases)
/// to Temp/Shots/<name>.png at any size (e.g. portrait), because the Game view
/// capture is unreliable when the Editor is in the background.
public static class DebugCapture
{
    public static string Capture(string name, int width = 1422, int height = 661)
    {
        Camera cam = Camera.main;
        if (cam == null) { var go = GameObject.Find("ARCamera") ?? GameObject.Find("Main Camera"); if (go) cam = go.GetComponent<Camera>(); }
        if (cam == null) return "no camera";

        var rt = new RenderTexture(width, height, 24);
        var prevTarget = cam.targetTexture;
        float prevAspect = cam.aspect;
        cam.targetTexture = rt;           // set first so canvases lay out against the capture size
        cam.aspect = (float)width / height;

        var canvases = Object.FindObjectsByType<Canvas>();
        var modes = new RenderMode[canvases.Length];
        var cams = new Camera[canvases.Length];
        var dists = new float[canvases.Length];
        for (int i = 0; i < canvases.Length; i++)
        {
            var c = canvases[i]; modes[i] = c.renderMode; cams[i] = c.worldCamera; dists[i] = c.planeDistance;
            if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.enabled)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam;
                c.planeDistance = Mathf.Max(cam.nearClipPlane + 0.02f, 1f - c.sortingOrder * 0.0008f);
            }
        }
        Canvas.ForceUpdateCanvases();
        foreach (var c in canvases) { var cs = c.GetComponent<UnityEngine.UI.CanvasScaler>(); if (cs) { cs.enabled = false; cs.enabled = true; } }
        Canvas.ForceUpdateCanvases();

        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0); tex.Apply();
        RenderTexture.active = null;

        cam.targetTexture = prevTarget; cam.aspect = prevAspect; cam.ResetAspect();
        for (int i = 0; i < canvases.Length; i++)
        {
            canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cams[i]; canvases[i].planeDistance = dists[i];
        }
        rt.Release();

        string dir = Application.dataPath + "/../Temp/Shots";
        System.IO.Directory.CreateDirectory(dir);
        string path = dir + "/" + name + ".png";
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }
}

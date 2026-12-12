using System;
using System.IO;
using UnityEngine;

/// <summary>Renders an overlay canvas into a PNG at a requested viewport size for validation evidence, restoring the canvas after.</summary>
public static class CanvasCapture
{
    /// <summary>Captures existing UI at a requested viewport size into the output folder, without changing or importing artwork.</summary>
    public static void Capture(Canvas canvas, string filename, int width = 1920, int height = 1080, string output = null)
    {
        if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("A capture needs an output folder.", nameof(output));
        string folder = output.TrimEnd('/', '\\') + "/";
        Directory.CreateDirectory(folder);
        var cameraObject = new GameObject("Validation Capture Camera", typeof(Camera));
        var camera = cameraObject.GetComponent<Camera>(); camera.enabled = false;
        camera.transform.position = new Vector3(0, 0, -1000); camera.orthographic = true; camera.orthographicSize = 1080;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color32(18, 34, 42, 255);
        var mode = canvas.renderMode; var previousCamera = canvas.worldCamera; float distance = canvas.planeDistance;
        var target = new RenderTexture(width, height, 24); var previousTarget = RenderTexture.active; Texture2D image = null;
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 100;
            camera.targetTexture = target; Canvas.ForceUpdateCanvases();
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null)
            {
                var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active render pipeline does not support UI capture requests.");
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
            }
            else camera.Render();
            RenderTexture.active = target;
            image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            File.WriteAllBytes(folder + filename, image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = mode; canvas.worldCamera = previousCamera; canvas.planeDistance = distance;
            camera.targetTexture = null; RenderTexture.active = previousTarget; target.Release();
            UnityEngine.Object.DestroyImmediate(target); if (image != null) UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(cameraObject); Canvas.ForceUpdateCanvases();
        }
    }
}

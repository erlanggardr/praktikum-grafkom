using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace YOLO.Praktikum13.Editor
{
    public static class P13PerformanceCheck
    {
        private const int Warmup = 120;
        private const int SampleCount = 300;

        [MenuItem("YOLO/P13 - 5. Benchmark A-B (Night, Play Mode)")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "P13_SciFiBay_Night")
                throw new InvalidOperationException("Jalankan scene Night dalam Play Mode.");
            if (Profiler.enabled) throw new InvalidOperationException("Hentikan perekaman Profiler sebelum benchmark.");
            new Measurement().Start();
        }

        private sealed class Measurement
        {
            private readonly UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
            private readonly ParticleSystem dust = GameObject.Find("VFX_SkylightDust").GetComponent<ParticleSystem>();
            private readonly Camera camera = GameObject.Find("Cam1_BayOverview").GetComponent<Camera>();
            private readonly SerializedObject ao;
            private readonly int originalSync = QualitySettings.vSyncCount;
            private readonly int originalTarget = Application.targetFrameRate;
            private readonly float originalScale;
            private readonly float originalDistance;
            private readonly bool originalDownsample;
            private readonly ParticleSystem.MinMaxCurve originalRate;
            private readonly int originalCap;
            private readonly string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../benchmarks"));
            private readonly System.Collections.Generic.List<string> rows = new();
            private int phase;
            private int frame;
            private int lastFrame;
            private int width, height;

            internal Measurement()
            {
                var feature = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset")
                    .OfType<ScriptableRendererFeature>().Single(f => f.name == "ScreenSpaceAmbientOcclusion");
                ao = new SerializedObject(feature);
                originalScale = pipeline.renderScale;
                originalDistance = pipeline.shadowDistance;
                originalDownsample = ao.FindProperty("m_Settings.Downsample").boolValue;
                originalRate = dust.emission.rateOverTime;
                originalCap = dust.main.maxParticles;
            }

            internal void Start()
            {
                Directory.CreateDirectory(directory);
                rows.Add("preset,pass,frame,frame_ms,draw_calls,batches,setpass_calls,triangles,vertices,particles");
                File.WriteAllText(Path.Combine(directory, "environment.txt"),
                    $"Unity {Application.unityVersion}\n{SystemInfo.operatingSystem}\nCPU: {SystemInfo.processorType}\n" +
                    $"GPU: {SystemInfo.graphicsDeviceName} / {SystemInfo.graphicsDeviceType}\n" +
                    $"Scene: {SceneManager.GetActiveScene().name}\nCamera: {camera.name} | {camera.transform.position:F2} | {camera.fieldOfView} deg\n" +
                    $"120 warmup + 300 sample frames per phase | VSync off | No FPS cap | PostFX on\n");
                UnityEngine.Object.FindFirstObjectByType<ShowcaseCameraAndPostFX>().SwitchToCamera(1);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                BeginPhase();
                EditorApplication.update += Tick;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
            }

            private void SetPreset(float scale, float shadows, bool downsample, ParticleSystem.MinMaxCurve rate, int cap)
            {
                pipeline.renderScale = scale;
                pipeline.shadowDistance = shadows;
                ao.Update();
                ao.FindProperty("m_Settings.Downsample").boolValue = downsample;
                ao.ApplyModifiedPropertiesWithoutUndo();
                var emission = dust.emission;
                emission.rateOverTime = rate;
                var main = dust.main;
                main.maxParticles = cap;
                dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                dust.Play();
            }

            private bool Optimized => phase == 1 || phase == 2;
            private string Preset => Optimized ? "optimized" : "baseline";

            private void BeginPhase()
            {
                SetPreset(Optimized ? .9f : 1f, Optimized ? 24f : 50f, Optimized,
                    Optimized ? 11f : 22f, Optimized ? 48 : 96);
                frame = 0;
                lastFrame = Time.frameCount;
            }

            private void Tick()
            {
                if (!EditorApplication.isPlaying || Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                frame++;
                if (frame == Warmup)
                {
                    if (phase == 0) { width = camera.pixelWidth; height = camera.pixelHeight; }
                    if (camera.pixelWidth != width || camera.pixelHeight != height)
                    {
                        Stop();
                        throw new InvalidOperationException("Resolusi Game View berubah selama pengukuran.");
                    }
                    if (phase < 2)
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(directory, Preset + ".png"));
                        Profiler.logFile = Path.Combine(directory, Preset + ".data");
                        Profiler.enableBinaryLog = true;
                        Profiler.enabled = true;
                    }
                    return;
                }

                if (frame <= Warmup) return;
                rows.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:F4},{4},{5},{6},{7},{8},{9}",
                    Preset, phase, frame - Warmup, Time.unscaledDeltaTime * 1000f,
                    UnityStats.drawCalls, UnityStats.batches, UnityStats.setPassCalls,
                    UnityStats.triangles, UnityStats.vertices, dust.particleCount));

                if (frame < Warmup + SampleCount) return;
                StopRecording();
                if (++phase < 4) { BeginPhase(); return; }

                File.WriteAllLines(Path.Combine(directory, "frames.csv"), rows);
                File.AppendAllText(Path.Combine(directory, "environment.txt"), $"Output Game View: {width} × {height}\n");
                Stop();
                Debug.Log($"Benchmark selesai di {directory}");
            }

            private static void StopRecording()
            {
                Profiler.enabled = false;
                Profiler.enableBinaryLog = false;
            }

            private void OnPlayModeChanged(PlayModeStateChange state)
            {
                if (state == PlayModeStateChange.ExitingPlayMode) Stop();
            }

            private void Stop()
            {
                EditorApplication.update -= Tick;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                StopRecording();
                SetPreset(originalScale, originalDistance, originalDownsample, originalRate, originalCap);
                QualitySettings.vSyncCount = originalSync;
                Application.targetFrameRate = originalTarget;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using RadiationLab.Core;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace RadiationLab.Runtime
{
    public sealed class SimulationHost : MonoBehaviour, ISimulationSession
    {
        public event Action SceneChanged;
        public event Action<int> SelectionChanged;
        public SimulationWorld World { get; private set; }
        public int Scenario { get; private set; }
        public int SelectedId { get; private set; } = -1;
        public bool Paused { get; set; }
        public float SimulationSpeed { get; set; } = 1;
        public float DoseScale { get; set; } = 100;
        public PerformanceSnapshot Performance { get; private set; }
        public IReadOnlyList<SimulationBody> Bodies => World.Bodies;
        readonly Stopwatch timer = new Stopwatch();
        readonly FrameTiming[] timing = new FrameTiming[1];
        Process process;
        double lastCpuTime;
        float accumulator, metricsTime, smoothedFrame = 1f / 60;
        double droppedTime, simulationMs, gpuMs, cpuMs;
        float cpuPercent;

        public void Initialize(int scenario)
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 120;
            process = Process.GetCurrentProcess();
            lastCpuTime = process.TotalProcessorTime.TotalSeconds;
            LoadScenario(scenario);
        }

        void Update()
        {
            if (World == null) return;
            if (Input.GetKeyDown(KeyCode.F12))
            {
                string folder = System.IO.Path.Combine(Application.dataPath,"..","Captures");
                System.IO.Directory.CreateDirectory(folder);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder,
                    "Scenario" + (Scenario+1) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"), 2);
            }
            float elapsed = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            smoothedFrame = Mathf.Lerp(smoothedFrame, Time.unscaledDeltaTime, 0.06f);
            timer.Restart();
            if (!Paused)
            {
                accumulator += elapsed * Mathf.Clamp(SimulationSpeed, 0.1f, 4);
                int steps = 0;
                while (accumulator >= SimulationWorld.FixedStep && steps++ < 16)
                {
                    World.Step(SimulationWorld.FixedStep);
                    accumulator -= SimulationWorld.FixedStep;
                }
                if (accumulator >= SimulationWorld.FixedStep)
                {
                    droppedTime += accumulator;
                    accumulator = 0;
                }
            }
            timer.Stop();
            simulationMs = simulationMs * 0.92 + timer.Elapsed.TotalMilliseconds * 0.08;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            {
                gpuMs = timing[0].gpuFrameTime; cpuMs = timing[0].cpuFrameTime;
            }
            metricsTime += Time.unscaledDeltaTime;
            if (metricsTime >= 0.5f)
            {
                double current = process.TotalProcessorTime.TotalSeconds;
                cpuPercent = (float)((current - lastCpuTime) / metricsTime / Environment.ProcessorCount * 100);
                lastCpuTime = current; metricsTime = 0;
            }
            Performance = new PerformanceSnapshot
            {
                Fps = 1 / Mathf.Max(smoothedFrame, 0.0001f), CpuPercent = cpuPercent,
                CpuFrameMs = cpuMs, GpuFrameMs = gpuMs, SimulationMs = simulationMs,
                DroppedTime = droppedTime, CapacityDrops = World.CapacityDrops,
                Particles = World.ParticleCount, Objects = Bodies.Count, Time = World.Time
            };
        }

        public EmitterSettings ReadEmitter() => World.Emitter.Copy();
        public void ChangeEmitter(EmitterSettings settings) { settings.Validate(); World.Emitter = settings.Copy(); }
        public SimulationBody ReadBody(int id) => World.FindBody(id)?.Copy();
        public void Select(int id) { SelectedId = id; SelectionChanged?.Invoke(id); }

        public void ChangeBody(SimulationBody settings)
        {
            var body = World.FindBody(settings.Id);
            if (body == null) return;
            body.Position = settings.Position;
            if (body.Kind != BodyKind.Graphite)
            {
                body.Size = NVector3.Clamp(settings.Size, new NVector3(0.08f), new NVector3(12));
                if (body.IsSphere) body.Size = new NVector3(body.Size.X);
            }
            body.Yaw = settings.Yaw; body.Enabled = settings.Enabled;
            body.Density = Mathf.Clamp(settings.Density, 0.01f, 8);
            body.Attenuation = Mathf.Clamp(settings.Attenuation, 0, 5);
            body.FieldStrength = Mathf.Clamp(settings.FieldStrength, -15, 15);
            body.Drag = Mathf.Clamp(settings.Drag, 0, 5);
            body.Reflectivity = Mathf.Clamp01(settings.Reflectivity);
            body.CriticalDose = Mathf.Clamp(settings.CriticalDose, 1, 1000);
            body.SecondaryRate = Mathf.Clamp(settings.SecondaryRate, 0, 1500);
            World.RebuildIndex();
        }

        public void MoveSelected(NVector3 position)
        {
            position = NVector3.Clamp(position, new NVector3(-12, 0.1f, -8), new NVector3(12, 8, 8));
            if (SelectedId == 0) { var emitter = ReadEmitter(); emitter.Position = position; ChangeEmitter(emitter); }
            else { var body = ReadBody(SelectedId); if (body != null) { body.Position = position; ChangeBody(body); } }
        }

        public void LoadScenario(int index)
        {
            Scenario = Mathf.Clamp(index, 0, 2);
            World = ScenarioCatalog.Create(Scenario);
            accumulator = 0; droppedTime = 0;
            Select(-1); SceneChanged?.Invoke();
        }

        public void AddBody(BodyKind kind)
        {
            if (Bodies.Count >= 256) return;
            int id = World.AddBody(ScenarioCatalog.CreateBody(kind, new NVector3(1, 1.5f, -4)));
            SceneChanged?.Invoke(); Select(id);
        }

        public void DeleteSelected()
        {
            if (SelectedId <= 0) return;
            World.RemoveBody(SelectedId); Select(-1); SceneChanged?.Invoke();
        }

        public void RebuildProbes(int columns, int rows, float size, float spacing)
        {
            var ids = new List<int>();
            foreach (var body in Bodies) if (body.IsGridProbe) ids.Add(body.Id);
            foreach (int id in ids) World.RemoveBody(id);
            columns = Mathf.Clamp(columns, 1, 12); rows = Mathf.Clamp(rows, 1, 12);
            for (int x = 0; x < columns && Bodies.Count < 256; x++)
            for (int z = 0; z < rows && Bodies.Count < 256; z++)
            {
                var body = ScenarioCatalog.CreateBody(BodyKind.Dosimeter,
                    new NVector3((x - (columns - 1) * 0.5f) * spacing + 3, 1.5f, (z - (rows - 1) * 0.5f) * spacing));
                body.Size = new NVector3(size); body.IsGridProbe = true; body.Name = "Сетка " + (x + 1) + ":" + (z + 1);
                World.AddBody(body);
            }
            Select(-1); SceneChanged?.Invoke();
        }

        public void ClearDose() => World.ClearDose();
        void OnDestroy() => process?.Dispose();
    }
}

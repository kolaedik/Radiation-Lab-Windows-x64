using System;
using System.Collections.Generic;
using System.Numerics;

namespace RadiationLab.Core
{
    public struct PerformanceSnapshot
    {
        public float Fps;
        public float CpuPercent;
        public double CpuFrameMs;
        public double GpuFrameMs;
        public double SimulationMs;
        public double DroppedTime;
        public long CapacityDrops;
        public int Particles;
        public int Objects;
        public double Time;
    }

    public interface ISimulationSession
    {
        event Action SceneChanged;
        event Action<int> SelectionChanged;
        int Scenario { get; }
        int SelectedId { get; }
        bool Paused { get; set; }
        float SimulationSpeed { get; set; }
        float DoseScale { get; set; }
        PerformanceSnapshot Performance { get; }
        IReadOnlyList<SimulationBody> Bodies { get; }
        EmitterSettings ReadEmitter();
        void ChangeEmitter(EmitterSettings settings);
        SimulationBody ReadBody(int id);
        void ChangeBody(SimulationBody settings);
        void Select(int id);
        void MoveSelected(Vector3 position);
        void LoadScenario(int index);
        void AddBody(BodyKind kind);
        void DeleteSelected();
        void RebuildProbes(int columns, int rows, float size, float spacing);
        void ClearDose();
    }
}

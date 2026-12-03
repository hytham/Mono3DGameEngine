using System;
using System.Collections.Generic;

namespace Mono3DGameEngine.Graphics;

public enum RenderResourceType
{
    Texture,
    RenderTarget,
    DepthStencil,
    Buffer
}

public sealed record RenderResourceHandle(string Name, RenderResourceType Type);

public sealed class RenderPass
{
    private readonly HashSet<string> _reads = new(StringComparer.Ordinal);
    private readonly HashSet<string> _writes = new(StringComparer.Ordinal);

    public string Name { get; }
    public IReadOnlyCollection<string> Reads => _reads;
    public IReadOnlyCollection<string> Writes => _writes;
    public Action Execute { get; set; }

    public RenderPass(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Render pass name cannot be empty.", nameof(name));
        Name = name;
    }

    public RenderPass ReadsResource(RenderResourceHandle resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        _reads.Add(resource.Name);
        return this;
    }

    public RenderPass WritesResource(RenderResourceHandle resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        _writes.Add(resource.Name);
        return this;
    }
}

public sealed record RenderGraphStatistics(int PassCount, int ResourceCount, int ExecutedPassCount, int DrawCallCount);

public sealed class RenderGraph
{
    private readonly object _gate = new();
    private readonly Dictionary<string, RenderResourceHandle> _resources = new(StringComparer.Ordinal);
    private readonly List<RenderPass> _passes = new();
    private readonly Dictionary<string, int> _drawCalls = new(StringComparer.Ordinal);

    public IReadOnlyCollection<RenderResourceHandle> Resources => _resources.Values;
    public IReadOnlyCollection<RenderPass> Passes => _passes;

    public RenderResourceHandle CreateResource(string name, RenderResourceType type)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Render resource name cannot be empty.", nameof(name));

        lock (_gate)
        {
            if (_resources.TryGetValue(name, out RenderResourceHandle existing))
            {
                if (existing.Type != type)
                    throw new InvalidOperationException($"Render resource '{name}' already has a different type.");
                return existing;
            }

            var resource = new RenderResourceHandle(name, type);
            _resources.Add(name, resource);
            return resource;
        }
    }

    public RenderPass AddPass(string name, Action execute = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Render pass name cannot be empty.", nameof(name));

        lock (_gate)
        {
            if (_passes.Exists(pass => pass.Name.Equals(name, StringComparison.Ordinal)))
                throw new InvalidOperationException($"Render pass '{name}' is already registered.");

            var pass = new RenderPass(name) { Execute = execute };
            _passes.Add(pass);
            return pass;
        }
    }

    public void RecordDrawCall(string passName, int count = 1)
    {
        if (string.IsNullOrWhiteSpace(passName))
            throw new ArgumentException("Render pass name cannot be empty.", nameof(passName));
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Draw-call count must be greater than zero.");

        lock (_gate)
        {
            if (!_passes.Exists(pass => pass.Name.Equals(passName, StringComparison.Ordinal)))
                throw new InvalidOperationException($"Render pass '{passName}' is not registered.");
            _drawCalls.TryGetValue(passName, out int existing);
            _drawCalls[passName] = checked(existing + count);
        }
    }

    public RenderGraphStatistics CompileAndExecute()
    {
        RenderPass[] ordered;
        lock (_gate)
        {
            ordered = TopologicalSortLocked();
        }

        foreach (RenderPass pass in ordered)
            pass.Execute?.Invoke();

        int drawCalls;
        lock (_gate)
        {
            drawCalls = 0;
            foreach (int count in _drawCalls.Values)
                drawCalls = checked(drawCalls + count);
        }

        return new RenderGraphStatistics(_passes.Count, _resources.Count, ordered.Length, drawCalls);
    }

    public RenderGraphStatistics Compile()
    {
        lock (_gate)
        {
            RenderPass[] ordered = TopologicalSortLocked();
            int drawCalls = 0;
            foreach (int count in _drawCalls.Values)
                drawCalls = checked(drawCalls + count);
            return new RenderGraphStatistics(_passes.Count, _resources.Count, 0, drawCalls);
        }
    }

    public void ResetFrame()
    {
        lock (_gate)
            _drawCalls.Clear();
    }

    private RenderPass[] TopologicalSortLocked()
    {
        var passByName = new Dictionary<string, RenderPass>(StringComparer.Ordinal);
        var dependencies = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var dependents = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (RenderPass pass in _passes)
        {
            passByName.Add(pass.Name, pass);
            dependencies.Add(pass.Name, new HashSet<string>(StringComparer.Ordinal));
            dependents.Add(pass.Name, new HashSet<string>(StringComparer.Ordinal));
        }

        var writerToPasses = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (RenderPass pass in _passes)
        {
            foreach (string writtenResource in pass.Writes)
            {
                if (!_resources.ContainsKey(writtenResource))
                    throw new InvalidOperationException($"Pass '{pass.Name}' writes undeclared resource '{writtenResource}'.");
                if (!writerToPasses.TryGetValue(writtenResource, out List<string> writers))
                {
                    writers = new List<string>();
                    writerToPasses.Add(writtenResource, writers);
                }
                writers.Add(pass.Name);
            }

            foreach (string readResource in pass.Reads)
            {
                if (!_resources.ContainsKey(readResource))
                    throw new InvalidOperationException($"Pass '{pass.Name}' reads undeclared resource '{readResource}'.");
            }
        }

        foreach (RenderPass pass in _passes)
        {
            foreach (string readResource in pass.Reads)
            {
                if (!writerToPasses.TryGetValue(readResource, out List<string> writers))
                    continue;
                foreach (string writer in writers)
                {
                    if (writer.Equals(pass.Name, StringComparison.Ordinal))
                        continue;
                    dependencies[pass.Name].Add(writer);
                    dependents[writer].Add(pass.Name);
                }
            }

            foreach (string writtenResource in pass.Writes)
            {
                if (!writerToPasses.TryGetValue(writtenResource, out List<string> writers))
                    continue;
                foreach (string writer in writers)
                {
                    if (!writer.Equals(pass.Name, StringComparison.Ordinal) && writerToPasses[writtenResource].Count > 1)
                        throw new InvalidOperationException($"Multiple passes write resource '{writtenResource}'.");
                }
            }
        }

        var ready = new SortedDictionary<string, RenderPass>(StringComparer.Ordinal);
        foreach (RenderPass pass in _passes)
        {
            if (dependencies[pass.Name].Count == 0)
                ready.Add(pass.Name, pass);
        }

        var result = new List<RenderPass>();
        while (ready.Count > 0)
        {
            KeyValuePair<string, RenderPass> first = default;
            foreach (KeyValuePair<string, RenderPass> item in ready)
            {
                first = item;
                break;
            }
            ready.Remove(first.Key);
            result.Add(first.Value);

            foreach (string dependent in dependents[first.Key])
            {
                dependencies[dependent].Remove(first.Key);
                if (dependencies[dependent].Count == 0)
                    ready.TryAdd(dependent, passByName[dependent]);
            }
        }

        if (result.Count != _passes.Count)
            throw new InvalidOperationException("Render graph contains a dependency cycle.");

        return result.ToArray();
    }
}

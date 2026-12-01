using FlockLauncher.Models;

namespace FlockLauncher.Services;

/// <summary>
/// Launches are serialized: one at a time, with a delay between them, and only while RAM/CPU are under the limits.
/// Each call is for a single account, so it can be cancelled per account.
/// </summary>
public class LaunchQueue
{
    readonly SemaphoreSlim _gate = new(1, 1);

    public async Task LaunchOneAsync(Account acc, long placeId, string? jobId,
        int delaySeconds, int maxRamPercent, int maxCpuPercent, CancellationToken ct)
    {
        acc.Status = "Queued...";
        await _gate.WaitAsync(ct);
        try
        {
            acc.Status = "Waiting for resources...";
            while (ResourceMonitor.RamPercent() > maxRamPercent || ResourceMonitor.CpuPercent() > maxCpuPercent)
                await Task.Delay(3000, ct);

            ct.ThrowIfCancellationRequested();
            acc.Status = "Launching...";
            var before = RobloxProcesses.Snapshot();
            await RobloxLauncher.LaunchAsync(acc, placeId, jobId);

            acc.Status = "Starting...";
            var pid = await RobloxProcesses.WaitForNewAsync(before, TimeSpan.FromSeconds(45), ct);
            acc.ProcessId = pid;
            acc.Status = pid != null ? "Running" : "Launched";
            ProcessTuner.ApplyAll(trimMemory: false);

            await Task.Delay(delaySeconds * 1000, ct);   // spacing before the next launch
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { acc.Status = "Error: " + ex.Message; }
        finally { _gate.Release(); }
    }
}

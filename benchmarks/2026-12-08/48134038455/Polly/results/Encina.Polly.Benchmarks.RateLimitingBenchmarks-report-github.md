```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.44 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   381.4 ns |     54.48 ns |    50.96 ns |   391.0 ns |  0.18 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   327.8 ns |     27.69 ns |    23.12 ns |   330.0 ns |  0.16 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,498.2 ns |    315.94 ns |   263.83 ns | 2,503.0 ns |  1.20 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,333.4 ns |    170.78 ns |   142.61 ns | 2,314.0 ns |  1.12 |    0.12 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,194.2 ns |    170.53 ns |   142.40 ns | 2,244.0 ns |  1.05 |    0.12 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   220.2 ns |     34.68 ns |    27.07 ns |   230.0 ns |  0.11 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,107.4 ns |    227.82 ns |   201.96 ns | 2,078.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   340.7 ns |  3,354.08 ns |   183.85 ns |   381.0 ns |  0.11 |    0.08 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   470.3 ns |  4,261.40 ns |   233.58 ns |   400.0 ns |  0.15 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,206.3 ns | 79,230.37 ns | 4,342.88 ns | 4,677.0 ns |  1.97 |    1.64 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,937.7 ns | 58,541.34 ns | 3,208.85 ns | 4,067.0 ns |  1.57 |    1.24 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,380.0 ns | 60,803.65 ns | 3,332.85 ns | 3,155.0 ns |  1.39 |    1.22 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   448.0 ns |  5,640.44 ns |   309.17 ns |   311.0 ns |  0.14 |    0.12 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,229.3 ns | 54,640.46 ns | 2,995.03 ns | 3,014.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    68.46 ns |     28.44 ns |    23.75 ns |    60.00 ns |  0.10 |    0.04 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    85.46 ns |     30.04 ns |    25.09 ns |    80.00 ns |  0.13 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   954.46 ns |    165.72 ns |   138.39 ns |   912.00 ns |  1.40 |    0.36 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |   782.00 ns |    187.72 ns |   156.76 ns |   741.00 ns |  1.15 |    0.34 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   731.15 ns |    124.96 ns |   104.35 ns |   721.00 ns |  1.07 |    0.28 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   128.00 ns |     53.92 ns |    47.80 ns |   105.00 ns |  0.19 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   711.00 ns |    184.39 ns |   153.98 ns |   691.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   247.00 ns |  3,477.19 ns |   190.60 ns |   240.00 ns |  0.16 |    0.20 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   210.33 ns |  3,780.03 ns |   207.20 ns |   150.00 ns |  0.14 |    0.19 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 2,964.67 ns | 44,863.04 ns | 2,459.09 ns | 2,454.00 ns |  1.94 |    2.44 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 3,031.00 ns | 38,535.29 ns | 2,112.25 ns | 2,563.00 ns |  1.98 |    2.29 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 2,731.00 ns | 40,692.13 ns | 2,230.47 ns | 2,264.00 ns |  1.79 |    2.23 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   267.00 ns |  3,294.85 ns |   180.60 ns |   260.00 ns |  0.17 |    0.20 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,121.67 ns | 51,728.54 ns | 2,835.42 ns | 2,394.00 ns |  1.00 |    0.00 |     440 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    71.75 ns |     18.94 ns |    14.78 ns |    70.00 ns |  0.09 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    83.86 ns |     56.59 ns |    50.17 ns |    60.00 ns |  0.10 |    0.06 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   952.31 ns |    137.74 ns |   115.02 ns |   971.00 ns |  1.13 |    0.24 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |   821.46 ns |    172.60 ns |   144.13 ns |   852.00 ns |  0.97 |    0.24 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   962.00 ns |    167.86 ns |   140.17 ns |   941.00 ns |  1.14 |    0.26 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    71.64 ns |     22.09 ns |    19.58 ns |    61.00 ns |  0.09 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   875.85 ns |    242.66 ns |   202.63 ns |   802.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   284.00 ns |  3,845.79 ns |   210.80 ns |   271.00 ns |  0.16 |    0.18 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   263.67 ns |  4,057.76 ns |   222.42 ns |   230.00 ns |  0.15 |    0.18 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,311.67 ns | 39,600.36 ns | 2,170.63 ns | 3,435.00 ns |  1.87 |    1.95 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 3,225.00 ns | 44,484.70 ns | 2,438.36 ns | 3,626.00 ns |  1.82 |    2.04 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 2,971.33 ns | 42,492.71 ns | 2,329.17 ns | 2,474.00 ns |  1.67 |    1.91 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   324.00 ns |  4,211.38 ns |   230.84 ns |   381.00 ns |  0.18 |    0.20 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 2,997.67 ns | 41,554.51 ns | 2,277.74 ns | 2,704.00 ns |  1.00 |    0.00 |     440 B |        1.00 |

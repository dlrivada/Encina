```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   267.9 ns |  29.85 ns |  23.30 ns |  0.14 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   244.1 ns |  69.80 ns |  58.29 ns |  0.13 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 2,456.5 ns | 385.47 ns | 341.71 ns |  1.28 |    0.18 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 2,198.8 ns | 181.05 ns | 151.19 ns |  1.15 |    0.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 1,989.5 ns | 196.45 ns | 174.15 ns |  1.04 |    0.10 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   262.8 ns |  51.39 ns |  42.92 ns |  0.14 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 1,921.4 ns | 112.13 ns |  93.63 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   320.6 ns |  45.16 ns |  66.20 ns |  0.16 |    0.04 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   215.0 ns |  52.64 ns |  70.28 ns |  0.11 |    0.04 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 2,146.6 ns |  88.00 ns | 120.45 ns |  1.08 |    0.10 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 2,169.8 ns | 166.71 ns | 228.19 ns |  1.09 |    0.14 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 1,861.3 ns | 130.35 ns | 174.02 ns |  0.93 |    0.11 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   273.9 ns |  55.35 ns |  75.77 ns |  0.14 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 2,007.3 ns | 125.33 ns | 171.55 ns |  1.00 |    0.00 |     440 B |        1.00 |

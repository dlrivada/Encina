```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   396.3 ns |  40.54 ns |  33.85 ns |  0.12 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   462.4 ns |  28.61 ns |  23.89 ns |  0.14 |    0.01 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 3,614.4 ns |  75.60 ns |  63.13 ns |  1.08 |    0.03 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 4,609.8 ns | 171.31 ns | 143.05 ns |  1.38 |    0.05 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 4,081.0 ns | 220.74 ns | 206.48 ns |  1.22 |    0.07 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   388.0 ns |  19.15 ns |  16.98 ns |  0.12 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 3,341.8 ns |  89.24 ns |  79.11 ns |  1.00 |    0.03 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   732.6 ns | 114.02 ns | 167.13 ns |  0.22 |    0.05 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   527.2 ns | 119.52 ns | 171.42 ns |  0.16 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 4,095.9 ns | 282.21 ns | 395.62 ns |  1.22 |    0.12 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 4,080.5 ns | 336.47 ns | 482.56 ns |  1.22 |    0.15 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 3,510.8 ns |  77.31 ns | 110.88 ns |  1.05 |    0.05 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   573.3 ns | 116.88 ns | 171.32 ns |  0.17 |    0.05 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 3,350.7 ns |  74.50 ns | 106.84 ns |  1.00 |    0.04 |     440 B |        1.00 |

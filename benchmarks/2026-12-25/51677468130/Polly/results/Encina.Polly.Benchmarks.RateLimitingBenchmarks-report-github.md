```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   468.2 ns |  46.48 ns |  36.29 ns |  0.15 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   576.0 ns |  65.29 ns |  57.88 ns |  0.19 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 3,784.8 ns | 397.32 ns | 331.78 ns |  1.22 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 3,897.3 ns | 224.91 ns | 187.81 ns |  1.25 |    0.07 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 3,150.1 ns |  83.22 ns |  64.98 ns |  1.01 |    0.04 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   509.4 ns | 128.39 ns | 113.81 ns |  0.16 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 3,115.1 ns | 126.33 ns | 105.49 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   460.6 ns |  66.14 ns |  94.85 ns |  0.16 |    0.03 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   424.4 ns |  52.53 ns |  75.33 ns |  0.15 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 3,351.1 ns |  65.94 ns |  90.25 ns |  1.15 |    0.06 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 3,379.1 ns | 134.26 ns | 179.23 ns |  1.16 |    0.08 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 3,125.9 ns | 141.17 ns | 188.45 ns |  1.08 |    0.08 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   510.1 ns |  56.63 ns |  79.39 ns |  0.18 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 2,908.6 ns |  90.89 ns | 121.33 ns |  1.00 |    0.00 |     440 B |        1.00 |

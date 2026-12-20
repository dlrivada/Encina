```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   379.3 ns |  41.89 ns |  37.13 ns |  0.18 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   329.7 ns |  50.15 ns |  41.88 ns |  0.16 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 2,495.9 ns | 210.87 ns | 176.09 ns |  1.20 |    0.12 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 2,179.8 ns | 139.01 ns | 108.53 ns |  1.05 |    0.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 2,266.3 ns | 301.29 ns | 251.59 ns |  1.09 |    0.14 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   273.3 ns |  19.80 ns |  16.53 ns |  0.13 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 2,089.9 ns | 195.36 ns | 163.14 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   178.8 ns |  24.10 ns |  32.99 ns |  0.09 |    0.02 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   327.9 ns |  47.51 ns |  68.14 ns |  0.17 |    0.04 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 2,143.2 ns | 158.07 ns | 216.37 ns |  1.11 |    0.13 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 2,128.7 ns | 116.64 ns | 159.66 ns |  1.11 |    0.10 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 1,970.0 ns | 136.36 ns | 191.16 ns |  1.02 |    0.11 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   216.9 ns |  36.52 ns |  51.20 ns |  0.11 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 1,931.3 ns |  80.00 ns | 109.50 ns |  1.00 |    0.00 |     440 B |        1.00 |

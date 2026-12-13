```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   555.3 ns | 376.28 ns | 351.97 ns |   432.0 ns |  0.33 |    0.22 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   380.8 ns | 159.02 ns | 148.75 ns |   391.0 ns |  0.22 |    0.10 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 1,167.8 ns | 317.17 ns | 264.85 ns | 1,041.0 ns |  0.69 |    0.23 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 1,226.5 ns | 430.95 ns | 359.87 ns | 1,085.0 ns |  0.72 |    0.27 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 2,245.8 ns | 757.71 ns | 591.57 ns | 2,351.0 ns |  1.32 |    0.47 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   131.4 ns |  75.91 ns |  67.30 ns |   112.5 ns |  0.08 |    0.04 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 1,811.8 ns | 635.73 ns | 496.34 ns | 1,617.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |            |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   451.9 ns | 143.55 ns | 210.42 ns |   440.0 ns |  0.45 |    0.22 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   289.2 ns | 142.72 ns | 200.08 ns |   206.0 ns |  0.29 |    0.21 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 1,719.2 ns | 510.75 ns | 681.83 ns | 1,682.0 ns |  1.72 |    0.74 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 1,107.1 ns | 178.47 ns | 244.30 ns | 1,032.0 ns |  1.11 |    0.31 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 1,933.1 ns | 616.80 ns | 864.66 ns | 1,752.0 ns |  1.93 |    0.93 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   363.4 ns | 171.38 ns | 251.20 ns |   327.0 ns |  0.36 |    0.26 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 1,037.0 ns | 154.35 ns | 211.28 ns | 1,024.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

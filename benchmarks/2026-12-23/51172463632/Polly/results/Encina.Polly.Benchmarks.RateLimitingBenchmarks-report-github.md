```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   340.6 ns |      43.13 ns |    36.01 ns |   341.0 ns |  0.13 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   408.0 ns |     103.30 ns |    96.63 ns |   370.0 ns |  0.16 |    0.04 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,290.6 ns |     175.85 ns |   155.89 ns | 3,310.0 ns |  1.28 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,129.0 ns |     264.23 ns |   234.24 ns | 3,149.5 ns |  1.22 |    0.13 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,687.9 ns |     323.88 ns |   270.46 ns | 2,724.0 ns |  1.05 |    0.13 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   365.8 ns |      87.53 ns |    73.09 ns |   360.0 ns |  0.14 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,580.1 ns |     219.21 ns |   183.05 ns | 2,614.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   537.3 ns |   2,111.89 ns |   115.76 ns |   471.0 ns |  0.12 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   450.3 ns |   1,585.25 ns |    86.89 ns |   500.0 ns |  0.10 |    0.05 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 7,180.3 ns |  92,881.27 ns | 5,091.14 ns | 4,266.0 ns |  1.65 |    1.38 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 6,032.3 ns |  84,426.58 ns | 4,627.71 ns | 4,136.0 ns |  1.39 |    1.23 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 9,334.0 ns | 118,454.87 ns | 6,492.91 ns | 7,321.0 ns |  2.15 |    1.78 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   604.7 ns |   2,490.81 ns |   136.53 ns |   651.0 ns |  0.14 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,919.0 ns |  79,085.09 ns | 4,334.92 ns | 4,036.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

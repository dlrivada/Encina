```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   238.1 ns |      67.48 ns |    56.34 ns |   230.0 ns |  0.11 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   269.7 ns |      66.69 ns |    52.07 ns |   275.5 ns |  0.13 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,319.9 ns |     229.58 ns |   179.24 ns | 2,403.0 ns |  1.12 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,528.8 ns |     327.72 ns |   255.86 ns | 2,568.5 ns |  1.22 |    0.14 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,106.2 ns |     219.94 ns |   183.66 ns | 2,094.0 ns |  1.01 |    0.11 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   364.9 ns |      79.53 ns |    70.50 ns |   365.5 ns |  0.18 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,087.0 ns |     173.24 ns |   144.66 ns | 2,073.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   410.3 ns |   2,295.40 ns |   125.82 ns |   400.0 ns |  0.12 |    0.10 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   494.0 ns |   4,693.53 ns |   257.27 ns |   351.0 ns |  0.14 |    0.13 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,687.0 ns |  65,539.28 ns | 3,592.43 ns | 3,145.0 ns |  1.32 |    1.50 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,127.7 ns |  65,026.40 ns | 3,564.32 ns | 3,645.0 ns |  1.45 |    1.56 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,897.3 ns |  63,457.55 ns | 3,478.32 ns | 3,796.0 ns |  1.38 |    1.51 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   560.7 ns |   4,117.20 ns |   225.68 ns |   571.0 ns |  0.16 |    0.14 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 6,773.0 ns | 113,634.45 ns | 6,228.69 ns | 4,797.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

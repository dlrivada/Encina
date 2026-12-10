```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    210.4 ns |      42.06 ns |    35.12 ns |   200.0 ns |  0.11 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    253.5 ns |      44.47 ns |    37.14 ns |   250.0 ns |  0.13 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |  2,130.8 ns |     177.14 ns |   138.30 ns | 2,123.0 ns |  1.08 |    0.09 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |  2,205.7 ns |     254.05 ns |   212.15 ns | 2,283.0 ns |  1.12 |    0.12 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |  2,073.9 ns |     200.37 ns |   167.31 ns | 2,053.0 ns |  1.05 |    0.10 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    279.6 ns |      29.32 ns |    25.99 ns |   280.0 ns |  0.14 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |  1,971.5 ns |     130.92 ns |   109.32 ns | 1,973.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |               |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |    360.7 ns |   3,561.98 ns |   195.24 ns |   431.0 ns |  0.13 |    0.10 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |    387.0 ns |   2,305.29 ns |   126.36 ns |   370.0 ns |  0.14 |    0.09 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 10,181.3 ns | 166,050.06 ns | 9,101.76 ns | 8,052.0 ns |  3.59 |    3.78 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           |  5,802.0 ns | 108,026.71 ns | 5,921.31 ns | 2,714.0 ns |  2.04 |    2.37 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           |  4,156.0 ns |  58,891.93 ns | 3,228.07 ns | 2,383.0 ns |  1.46 |    1.41 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |    457.7 ns |   2,516.93 ns |   137.96 ns |   511.0 ns |  0.16 |    0.10 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           |  4,143.0 ns |  57,897.23 ns | 3,173.54 ns | 3,035.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

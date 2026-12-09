```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   222.1 ns |     47.65 ns |    39.79 ns |   235.0 ns |  0.10 |    0.03 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   344.1 ns |     62.07 ns |    55.02 ns |   323.0 ns |  0.16 |    0.04 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,233.9 ns |    170.43 ns |   133.06 ns | 2,225.0 ns |  1.02 |    0.24 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 5,744.3 ns |  4,614.08 ns | 4,316.02 ns | 2,706.0 ns |  2.62 |    2.04 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,907.7 ns |    172.44 ns |   134.63 ns | 1,890.0 ns |  0.87 |    0.20 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   184.5 ns |     19.27 ns |    16.09 ns |   179.0 ns |  0.08 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,541.5 ns |  2,100.00 ns | 1,639.54 ns | 2,093.5 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   662.7 ns |  3,411.84 ns |   187.01 ns |   621.0 ns |  0.16 |    0.12 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   577.0 ns |  6,216.61 ns |   340.75 ns |   505.0 ns |  0.14 |    0.13 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,620.3 ns | 54,966.13 ns | 3,012.88 ns | 6,188.0 ns |  1.40 |    1.20 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,582.3 ns | 55,818.12 ns | 3,059.58 ns | 6,006.0 ns |  1.39 |    1.20 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,257.7 ns | 54,028.37 ns | 2,961.48 ns | 5,747.0 ns |  1.31 |    1.14 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   623.3 ns |  5,545.68 ns |   303.98 ns |   475.0 ns |  0.16 |    0.13 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,641.0 ns | 60,985.06 ns | 3,342.80 ns | 5,965.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

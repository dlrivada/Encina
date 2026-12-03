```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.32GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.56 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   552.2 ns |    233.06 ns |   218.00 ns |   560.0 ns |  0.59 |    0.27 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   482.2 ns |    196.58 ns |   164.15 ns |   504.0 ns |  0.52 |    0.21 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,180.2 ns |    536.26 ns |   418.67 ns | 1,036.0 ns |  1.27 |    0.53 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,182.6 ns |    366.74 ns |   306.25 ns | 1,026.0 ns |  1.27 |    0.44 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,486.8 ns |  1,069.24 ns |   892.86 ns | 2,516.0 ns |  2.68 |    1.14 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   143.4 ns |     76.58 ns |    67.89 ns |   119.0 ns |  0.15 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   994.8 ns |    356.59 ns |   297.77 ns |   863.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   624.7 ns |  8,709.97 ns |   477.42 ns |   471.0 ns |  0.28 |    0.32 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   641.3 ns |  5,682.28 ns |   311.46 ns |   485.0 ns |  0.29 |    0.27 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,768.3 ns | 50,428.34 ns | 2,764.15 ns | 4,908.0 ns |  2.14 |    2.15 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,450.7 ns | 53,215.61 ns | 2,916.93 ns | 4,658.0 ns |  2.45 |    2.39 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 3,845.0 ns | 52,724.66 ns | 2,890.02 ns | 3,541.0 ns |  1.73 |    1.95 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           | 1,320.0 ns | 26,590.64 ns | 1,457.52 ns |   481.0 ns |  0.59 |    0.85 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,763.7 ns | 50,632.50 ns | 2,775.34 ns | 3,565.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

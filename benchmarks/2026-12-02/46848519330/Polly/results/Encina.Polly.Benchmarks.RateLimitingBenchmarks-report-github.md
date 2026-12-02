```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.53 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   397.4 ns |    164.70 ns |   146.00 ns |   420.0 ns |  0.41 |    0.18 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   433.6 ns |    195.62 ns |   182.98 ns |   451.0 ns |  0.44 |    0.21 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,214.9 ns |    497.57 ns |   415.50 ns | 1,005.0 ns |  1.25 |    0.51 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,087.8 ns |    465.84 ns |   363.70 ns |   901.0 ns |  1.12 |    0.45 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 1,011.3 ns |    350.25 ns |   292.47 ns |   925.0 ns |  1.04 |    0.38 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   150.7 ns |     71.74 ns |    63.59 ns |   131.0 ns |  0.15 |    0.07 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 1,039.1 ns |    352.97 ns |   294.74 ns |   911.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   460.3 ns |  2,418.68 ns |   132.58 ns |   516.0 ns |  0.24 |    0.21 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   402.3 ns |  1,936.44 ns |   106.14 ns |   457.0 ns |  0.21 |    0.18 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,532.0 ns | 43,288.73 ns | 2,372.80 ns | 3,986.0 ns |  1.83 |    1.99 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,190.7 ns | 40,215.90 ns | 2,204.37 ns | 4,710.0 ns |  2.17 |    2.14 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,551.0 ns | 49,909.25 ns | 2,735.69 ns | 3,193.0 ns |  2.36 |    2.44 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   517.3 ns |  2,396.42 ns |   131.36 ns |   443.0 ns |  0.27 |    0.23 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,283.7 ns | 43,309.78 ns | 2,373.95 ns | 3,230.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

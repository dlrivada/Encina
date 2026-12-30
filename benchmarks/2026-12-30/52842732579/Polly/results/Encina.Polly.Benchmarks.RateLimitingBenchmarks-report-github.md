```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   138.79 ns |     57.06 ns |    50.58 ns |   125.50 ns |  0.20 |    0.08 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   119.38 ns |     60.35 ns |    50.40 ns |   110.00 ns |  0.17 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   843.46 ns |    204.93 ns |   171.12 ns |   821.00 ns |  1.21 |    0.30 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 1,043.85 ns |    150.09 ns |   125.33 ns | 1,041.00 ns |  1.49 |    0.29 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   892.85 ns |    132.31 ns |   110.48 ns |   882.00 ns |  1.28 |    0.25 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    72.46 ns |     25.92 ns |    21.65 ns |    70.00 ns |  0.10 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   714.15 ns |    130.70 ns |   109.14 ns |   701.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   287.00 ns |  4,868.96 ns |   266.88 ns |   220.00 ns |  0.14 |    0.19 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   364.00 ns |  7,252.81 ns |   397.55 ns |   231.00 ns |  0.18 |    0.27 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 5,775.33 ns | 66,221.36 ns | 3,629.82 ns | 7,130.00 ns |  2.88 |    3.13 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,149.67 ns | 49,367.10 ns | 2,705.98 ns | 4,016.00 ns |  2.07 |    2.28 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 3,251.33 ns | 42,482.19 ns | 2,328.59 ns | 3,645.00 ns |  1.62 |    1.86 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   247.33 ns |  5,468.26 ns |   299.73 ns |   111.00 ns |  0.12 |    0.19 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,519.00 ns | 46,587.30 ns | 2,553.61 ns | 3,546.00 ns |  1.00 |    0.00 |     440 B |        1.00 |

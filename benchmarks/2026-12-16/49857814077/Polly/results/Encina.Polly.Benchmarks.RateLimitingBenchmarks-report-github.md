```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.63 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |    71.62 ns |     33.92 ns |    28.32 ns |    70.00 ns |  0.09 |    0.04 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |    62.38 ns |     29.75 ns |    24.84 ns |    51.00 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           |   831.31 ns |     98.34 ns |    82.12 ns |   812.00 ns |  1.04 |    0.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           |   841.38 ns |    104.53 ns |    87.28 ns |   851.00 ns |  1.05 |    0.16 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           |   857.31 ns |     87.45 ns |    73.02 ns |   851.00 ns |  1.07 |    0.15 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |    63.92 ns |     18.16 ns |    15.17 ns |    60.00 ns |  0.08 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           |   809.77 ns |    113.88 ns |    95.10 ns |   811.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |             |              |             |             |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   220.33 ns |  3,603.79 ns |   197.54 ns |   160.00 ns |  0.11 |    0.13 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   180.00 ns |  3,950.93 ns |   216.56 ns |    60.00 ns |  0.09 |    0.13 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 3,231.33 ns | 41,203.69 ns | 2,258.51 ns | 3,405.00 ns |  1.55 |    1.63 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 2,978.33 ns | 43,459.81 ns | 2,382.18 ns | 2,454.00 ns |  1.43 |    1.61 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 3,021.33 ns | 42,126.11 ns | 2,309.07 ns | 2,243.00 ns |  1.45 |    1.59 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   267.67 ns |  3,931.23 ns |   215.48 ns |   251.00 ns |  0.13 |    0.15 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 3,241.67 ns | 39,736.54 ns | 2,178.09 ns | 3,265.00 ns |  1.00 |    0.00 |     440 B |        1.00 |
